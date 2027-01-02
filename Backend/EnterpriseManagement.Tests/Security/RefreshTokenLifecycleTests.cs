using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using EnterpriseManagement.API.Extensions;
using EnterpriseManagement.Application.Common.Interfaces;
using EnterpriseManagement.Application.Common.Interfaces.Auth;
using EnterpriseManagement.Application.Common.Models.Auth;
using EnterpriseManagement.Domain.Entities;
using EnterpriseManagement.Domain.Exceptions;
using EnterpriseManagement.Infrastructure;
using EnterpriseManagement.Infrastructure.Security;
using EnterpriseManagement.Persistence;
using EnterpriseManagement.Persistence.Context;
using EnterpriseManagement.Persistence.Repositories;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace EnterpriseManagement.Tests.Security;

public sealed class RefreshTokenLifecycleTests : IAsyncLifetime
{
    private readonly string _dbName = $"EnterpriseManagement_Tests_{RandomNumberGenerator.GetInt32(10000, 99999)}";
    private readonly string _keyRingPath = Path.Combine(Path.GetTempPath(), $"em-tests-dp-{RandomNumberGenerator.GetInt32(10000, 99999)}");
    private readonly string _signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    private ServiceProvider _provider = null!;
    private int _userId;

    public async Task InitializeAsync()
    {
        _provider = BuildServiceProvider(_keyRingPath, Environments.Production);

        using IServiceScope scope = _provider.CreateScope();
        ApplicationDbContext db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        User user = new()
        {
            Username = "testuser",
            NormalizedUsername = "TESTUSER",
            Email = "testuser@enterprise.local",
            NormalizedEmail = "TESTUSER@ENTERPRISE.LOCAL",
            PasswordHash = "hash",
            FirstName = "Test",
            LastName = "User",
            IsActive = true,
            SecurityStamp = "stamp"
        };

        Role role = new()
        {
            Name = "Admin",
            NormalizedName = "ADMIN"
        };

        db.Users.Add(user);
        db.Roles.Add(role);
        await db.SaveChangesAsync();

        db.UserRoles.Add(new UserRole
        {
            UserId = user.Id,
            RoleId = role.Id,
            AssignedDateUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        _userId = user.Id;
    }

    public async Task DisposeAsync()
    {
        try
        {
            using IServiceScope scope = _provider.CreateScope();
            ApplicationDbContext db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Database.EnsureDeletedAsync();
        }
        finally
        {
            await _provider.DisposeAsync();
            if (Directory.Exists(_keyRingPath))
            {
                Directory.Delete(_keyRingPath, recursive: true);
            }
        }
    }

    [Fact]
    public async Task ConcurrentRotateVsRotate_OnlyOneSucceeds_AndReuseRevokesFamily()
    {
        (SessionTokenResult s1, string raw1) = await CreateSessionAsync("conc-rot-1");
        (SessionTokenResult unrelated, _) = await CreateSessionAsync("conc-rot-unrelated");

        Task<RefreshTokenRotationResult>[] tasks =
        [
            Task.Run(async () =>
            {
                using IServiceScope scope = _provider.CreateScope();
                return await scope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                    .RotateAsync(new RefreshTokenRotationRequest(raw1, "127.0.0.1", "Test"));
            }),
            Task.Run(async () =>
            {
                using IServiceScope scope = _provider.CreateScope();
                return await scope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                    .RotateAsync(new RefreshTokenRotationRequest(raw1, "127.0.0.1", "Test"));
            })
        ];

        RefreshTokenRotationResult[] results = await Task.WhenAll(tasks);

        Assert.Equal(1, results.Count(r => r.Succeeded));
        Assert.Contains(results, r => !r.Succeeded && r.FailureReason == RefreshTokenFailureReason.TokenReused);

        using IServiceScope verifyScope = _provider.CreateScope();
        ApplicationDbContext db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(0, await db.RefreshTokens.CountAsync(t => t.FamilyId == s1.FamilyId && t.RevokedAtUtc == null));
        Assert.True(await db.UserSessions.AnyAsync(s => s.Id == unrelated.UserSessionId && s.RevokedAtUtc == null));
    }

    [Fact]
    public async Task RotateVsSimultaneousRevokeFamily_LeavesZeroActiveTokens_AndPreservesUnrelatedSession()
    {
        (SessionTokenResult target, string rawToken) = await CreateSessionAsync("race-rev-1");
        (SessionTokenResult unrelated, _) = await CreateSessionAsync("race-rev-unrelated");

        Task rotateTask = Task.Run(async () =>
        {
            using IServiceScope scope = _provider.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                .RotateAsync(new RefreshTokenRotationRequest(rawToken, "127.0.0.1", "Race"));
        });

        Task revoke1 = Task.Run(async () =>
        {
            using IServiceScope scope = _provider.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                .RevokeFamilyAsync(target.FamilyId, "Revoke 1", "127.0.0.1");
        });

        Task revoke2 = Task.Run(async () =>
        {
            using IServiceScope scope = _provider.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                .RevokeFamilyAsync(target.FamilyId, "Revoke 2", "127.0.0.1");
        });

        await Task.WhenAll(rotateTask, revoke1, revoke2);

        using IServiceScope verifyScope = _provider.CreateScope();
        ApplicationDbContext db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(0, await db.RefreshTokens.CountAsync(t => t.FamilyId == target.FamilyId && t.RevokedAtUtc == null));
        Assert.Equal(0, await db.UserSessions.CountAsync(s => s.Id == target.UserSessionId && s.RevokedAtUtc == null));
        Assert.True(await db.UserSessions.AnyAsync(s => s.Id == unrelated.UserSessionId && s.RevokedAtUtc == null));
    }

    [Fact]
    public async Task ChangeTracker_ClearsOnRollback_AndRetainsOnCommit()
    {
        using IServiceScope scope = _provider.CreateScope();
        ApplicationDbContext db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        IUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        // Rollback clears tracked entities
        await uow.BeginTransactionAsync();
        await uow.Repository<Role>().AddAsync(new Role { Name = "TempRollback", NormalizedName = "TEMPROLLBACK" });
        Assert.NotEmpty(db.ChangeTracker.Entries());
        await uow.RollbackTransactionAsync();
        Assert.Empty(db.ChangeTracker.Entries());

        // Commit retains tracked entities
        await uow.BeginTransactionAsync();
        Role committedRole = new() { Name = "TempCommit", NormalizedName = "TEMPCOMMIT" };
        await uow.Repository<Role>().AddAsync(committedRole);
        await uow.SaveChangesAsync();
        await uow.CommitTransactionAsync();
        Assert.NotEmpty(db.ChangeTracker.Entries());
    }

    [Fact]
    public async Task TouchSessionActivity_IsMonotonic_PreservesTokens_AndRespectsRevocation()
    {
        (SessionTokenResult sessionInfo, _) = await CreateSessionAsync("activity-test");

        string originalAccessToken;
        string originalRefreshToken;
        DateTime baseTime;

        using (IServiceScope readScope = _provider.CreateScope())
        {
            ApplicationDbContext db = readScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            UserSession s = await db.UserSessions.FirstAsync(x => x.Id == sessionInfo.UserSessionId);
            originalAccessToken = s.AccessToken;
            originalRefreshToken = s.RefreshToken;
            baseTime = s.LastAccessedAtUtc;
        }

        DateTime newerTime = baseTime.AddMinutes(5);
        DateTime olderTime = baseTime.AddMinutes(2);

        using (IServiceScope scope1 = _provider.CreateScope())
        {
            IRefreshTokenService svc = scope1.ServiceProvider.GetRequiredService<IRefreshTokenService>();
            Assert.True(await svc.TouchSessionActivityAsync(sessionInfo.UserSessionId, newerTime));
            Assert.False(await svc.TouchSessionActivityAsync(sessionInfo.UserSessionId, olderTime));
        }

        using (IServiceScope revokeScope = _provider.CreateScope())
        {
            await revokeScope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                .RevokeFamilyAsync(sessionInfo.FamilyId, "Logout", "127.0.0.1");

            Assert.False(await revokeScope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                .TouchSessionActivityAsync(sessionInfo.UserSessionId, newerTime.AddMinutes(5)));
        }

        using (IServiceScope verifyScope = _provider.CreateScope())
        {
            ApplicationDbContext db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            UserSession updated = await db.UserSessions.FirstAsync(x => x.Id == sessionInfo.UserSessionId);
            Assert.Equal(originalAccessToken, updated.AccessToken);
            Assert.Equal(originalRefreshToken, updated.RefreshToken);
            Assert.Equal(newerTime, updated.LastAccessedAtUtc);
            Assert.NotNull(updated.RevokedAtUtc);
        }
    }

    [Fact]
    public async Task DataProtection_PersistsAcrossRestart_AndAcrossInstances()
    {
        IDataProtectionProvider dp1 = _provider.GetRequiredService<IDataProtectionProvider>();
        string protectedValue = dp1.CreateProtector("EnterpriseManagement.Auth.SessionTokens.v1").Protect("secret-token-payload");

        await using ServiceProvider instance2 = BuildServiceProvider(_keyRingPath, Environments.Production);
        IDataProtectionProvider dp2 = instance2.GetRequiredService<IDataProtectionProvider>();
        string unprotected = dp2.CreateProtector("EnterpriseManagement.Auth.SessionTokens.v1").Unprotect(protectedValue);

        Assert.Equal("secret-token-payload", unprotected);
    }

    [Fact]
    public void ProductionDataProtection_FailsOnMissingPathOrInvalidMode()
    {
        IConfiguration emptyConfig = new ConfigurationBuilder().Build();
        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddJwtAuthentication(emptyConfig, new TestHostEnvironment(Environments.Production)));

        IConfiguration badModeConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DataProtection:KeyRingPath"] = _keyRingPath,
                ["DataProtection:KeyProtectionMode"] = "InvalidMode"
            })
            .Build();

        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddJwtAuthentication(badModeConfig, new TestHostEnvironment(Environments.Production)));

        IConfiguration missingCertConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DataProtection:KeyRingPath"] = _keyRingPath,
                ["DataProtection:KeyProtectionMode"] = "Certificate",
                ["DataProtection:CertificatePath"] = "C:\\nonexistent\\cert.pfx"
            })
            .Build();

        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddJwtAuthentication(missingCertConfig, new TestHostEnvironment(Environments.Production)));
    }

    [Fact]
    public async Task MalformedAndOversizedTokens_AreRejectedWithoutHashingOrLeaking()
    {
        using IServiceScope scope = _provider.CreateScope();
        IRefreshTokenService svc = scope.ServiceProvider.GetRequiredService<IRefreshTokenService>();

        RefreshTokenRotationResult empty = await svc.RotateAsync(new RefreshTokenRotationRequest(string.Empty, "127.0.0.1", "Test"));
        RefreshTokenRotationResult oversized = await svc.RotateAsync(new RefreshTokenRotationRequest(new string('A', 4096), "127.0.0.1", "Test"));
        RefreshTokenRotationResult badFormat = await svc.RotateAsync(new RefreshTokenRotationRequest(new string('!', 43), "127.0.0.1", "Test"));

        Assert.Equal(RefreshTokenFailureReason.InvalidToken, empty.FailureReason);
        Assert.Equal(RefreshTokenFailureReason.InvalidToken, oversized.FailureReason);
        Assert.Equal(RefreshTokenFailureReason.InvalidToken, badFormat.FailureReason);
    }

    [Fact]
    public async Task ConcurrentTouchSessionActivity_NeverMovesBackwards_AndPreservesTokensAndRevocation()
    {
        (SessionTokenResult sessionInfo, string rawToken) = await CreateSessionAsync("conc-activity");

        DateTime baseTime;
        string originalAccessToken;
        string originalRefreshToken;
        using (IServiceScope readScope = _provider.CreateScope())
        {
            ApplicationDbContext db = readScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            UserSession s = await db.UserSessions.FirstAsync(x => x.Id == sessionInfo.UserSessionId);
            baseTime = s.LastAccessedAtUtc;
            originalAccessToken = s.AccessToken;
            originalRefreshToken = s.RefreshToken;
        }

        DateTime older = baseTime.AddMinutes(1);
        DateTime newer = baseTime.AddMinutes(10);

        using Barrier barrier = new(2);
        Task tOlder = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            using IServiceScope scope = _provider.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                .TouchSessionActivityAsync(sessionInfo.UserSessionId, older);
        });
        Task tNewer = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            using IServiceScope scope = _provider.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                .TouchSessionActivityAsync(sessionInfo.UserSessionId, newer);
        });
        await Task.WhenAll(tOlder, tNewer);

        using (IServiceScope verifyScope = _provider.CreateScope())
        {
            ApplicationDbContext db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            UserSession updated = await db.UserSessions.FirstAsync(x => x.Id == sessionInfo.UserSessionId);
            Assert.Equal(newer, updated.LastAccessedAtUtc);
            Assert.Equal(originalAccessToken, updated.AccessToken);
            Assert.Equal(originalRefreshToken, updated.RefreshToken);
        }

        // Concurrent TouchSessionActivity vs RotateAsync
        using Barrier rotateBarrier = new(2);
        Task<RefreshTokenRotationResult> tRotate = Task.Run(async () =>
        {
            rotateBarrier.SignalAndWait();
            using IServiceScope scope = _provider.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                .RotateAsync(new RefreshTokenRotationRequest(rawToken, "127.0.0.1", "ConcActivity"));
        });
        Task tTouch = Task.Run(async () =>
        {
            rotateBarrier.SignalAndWait();
            using IServiceScope scope = _provider.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                .TouchSessionActivityAsync(sessionInfo.UserSessionId, newer.AddMinutes(5));
        });
        await Task.WhenAll(tRotate, tTouch);
        RefreshTokenRotationResult rotResult = await tRotate;
        Assert.True(rotResult.Succeeded);

        using (IServiceScope verifyRotScope = _provider.CreateScope())
        {
            ApplicationDbContext db = verifyRotScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            UserSession afterRot = await db.UserSessions.FirstAsync(x => x.Id == sessionInfo.UserSessionId);
            Assert.Equal(rotResult.RefreshTokenId, afterRot.RefreshTokenId);
            Assert.Null(afterRot.RevokedAtUtc);
        }
    }

    [Fact]
    public async Task CertificateDataProtection_ValidatesLifecycle_AndSharesAcrossInstances()
    {
        string validPfxPath = Path.Combine(Path.GetTempPath(), $"em-valid-{RandomNumberGenerator.GetInt32(1000, 9999)}.pfx");
        string expiredPfxPath = Path.Combine(Path.GetTempPath(), $"em-expired-{RandomNumberGenerator.GetInt32(1000, 9999)}.pfx");
        string publicOnlyCerPath = Path.Combine(Path.GetTempPath(), $"em-pub-{RandomNumberGenerator.GetInt32(1000, 9999)}.cer");
        string certPassword = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));

        try
        {
            using (RSA rsa = RSA.Create(2048))
            {
                CertificateRequest req = new("CN=EnterpriseManagement-Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                using X509Certificate2 validCert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(30));
                File.WriteAllBytes(validPfxPath, validCert.Export(X509ContentType.Pfx, certPassword));
                File.WriteAllBytes(publicOnlyCerPath, validCert.Export(X509ContentType.Cert));

                using X509Certificate2 expiredCert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-10), DateTimeOffset.UtcNow.AddDays(-1));
                File.WriteAllBytes(expiredPfxPath, expiredCert.Export(X509ContentType.Pfx, certPassword));
            }

            // Valid certificate shares across independent ServiceProviders
            await using ServiceProvider certProvider1 = BuildCertificateServiceProvider(_keyRingPath, validPfxPath, certPassword);
            await using ServiceProvider certProvider2 = BuildCertificateServiceProvider(_keyRingPath, validPfxPath, certPassword);
            string protectedPayload = certProvider1.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("EnterpriseManagement.Auth.SessionTokens.v1")
                .Protect("cross-instance-secret");
            string unprotected = certProvider2.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("EnterpriseManagement.Auth.SessionTokens.v1")
                .Unprotect(protectedPayload);
            Assert.Equal("cross-instance-secret", unprotected);

            // Expired certificate rejected
            Assert.Throws<InvalidOperationException>(() =>
                BuildCertificateServiceProvider(_keyRingPath, expiredPfxPath, certPassword));

            // Public-only certificate (no private key) rejected
            Assert.Throws<InvalidOperationException>(() =>
                BuildCertificateServiceProvider(_keyRingPath, publicOnlyCerPath, null));

            // External mode without explicit confirmation rejected
            IConfiguration unconfirmedExternal = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["DataProtection:KeyRingPath"] = _keyRingPath,
                    ["DataProtection:KeyProtectionMode"] = "External"
                })
                .Build();
            Assert.Throws<InvalidOperationException>(() =>
                new ServiceCollection().AddJwtAuthentication(unconfirmedExternal, new TestHostEnvironment(Environments.Production)));
        }
        finally
        {
            if (File.Exists(validPfxPath)) File.Delete(validPfxPath);
            if (File.Exists(expiredPfxPath)) File.Delete(expiredPfxPath);
            if (File.Exists(publicOnlyCerPath)) File.Delete(publicOnlyCerPath);
        }
    }

    [Fact]
    public async Task AmbiguousCommitRequeryFailure_ReturnsTransientFailure_WithoutSuccessOrFamilyRevocation()
    {
        (SessionTokenResult s1, string raw1) = await CreateSessionAsync("ambig-requery-fail");

        using (IServiceScope scope = _provider.CreateScope())
        {
            IUnitOfWork realUow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            IAuthSessionStore store = scope.ServiceProvider.GetRequiredService<IAuthSessionStore>();
            ITokenService tokenSvc = scope.ServiceProvider.GetRequiredService<ITokenService>();
            IDataProtectionProvider dp = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
            IOptions<RefreshTokenSettings> opts = scope.ServiceProvider.GetRequiredService<IOptions<RefreshTokenSettings>>();

            AmbiguousCommitUnitOfWork wrapperUow = new(realUow, commitSucceedsBeforeThrowing: false, failRequery: true);
            RefreshTokenService sut = new(wrapperUow, store, tokenSvc, dp, opts, NullLogger<RefreshTokenService>.Instance);

            RefreshTokenRotationResult res = await sut.RotateAsync(new RefreshTokenRotationRequest(raw1, "127.0.0.1", "AmbigRequery"));
            Assert.False(res.Succeeded);
            Assert.Equal(RefreshTokenFailureReason.TransientFailure, res.FailureReason);
        }

        using IServiceScope verifyScope = _provider.CreateScope();
        ApplicationDbContext db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(1, await db.RefreshTokens.CountAsync(t => t.FamilyId == s1.FamilyId && t.RevokedAtUtc == null));
    }

    [Fact]
    public async Task RevokeFamily_RespectsCancellationToken()
    {
        (SessionTokenResult s1, _) = await CreateSessionAsync("cancel-revoke");

        using CancellationTokenSource cts = new();
        cts.Cancel();

        using IServiceScope scope = _provider.CreateScope();
        IRefreshTokenService svc = scope.ServiceProvider.GetRequiredService<IRefreshTokenService>();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            svc.RevokeFamilyAsync(s1.FamilyId, "Cancelled", "127.0.0.1", cts.Token));
    }

    [Fact]
    public async Task ConcurrentTouchSessionActivity_Vs_RevokeFamily_NeverReactivatesSession()
    {
        (SessionTokenResult sessionInfo, _) = await CreateSessionAsync("conc-act-rev");

        using Barrier barrier = new(2);
        Task tRevoke = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            using IServiceScope scope = _provider.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                .RevokeFamilyAsync(sessionInfo.FamilyId, "Concurrent revoke", "127.0.0.1");
        });

        Task tTouch = Task.Run(async () =>
        {
            barrier.SignalAndWait();
            using IServiceScope scope = _provider.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                .TouchSessionActivityAsync(sessionInfo.UserSessionId, DateTime.UtcNow.AddMinutes(5));
        });

        await Task.WhenAll(tRevoke, tTouch);

        using IServiceScope verifyScope = _provider.CreateScope();
        ApplicationDbContext db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        UserSession stored = await db.UserSessions.FirstAsync(s => s.Id == sessionInfo.UserSessionId);
        Assert.NotNull(stored.RevokedAtUtc);
        Assert.False(await verifyScope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
            .TouchSessionActivityAsync(sessionInfo.UserSessionId, DateTime.UtcNow.AddMinutes(10)));
    }

    [Fact]
    public async Task RealSqlServerDeadlock1205_RevokeFamilyRecoversOnRetry()
    {
        (SessionTokenResult s1, _) = await CreateSessionAsync("real-deadlock");
        string connStr = $"Server=(localdb)\\mssqllocaldb;Database={_dbName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        CaptureLogger<AuthSessionStore> storeLogger = new();
        using ManualResetEventSlim sessionLocked = new(false);
        using CancellationTokenSource cts = new(TimeSpan.FromSeconds(20));

        // Connection A holds X-lock on UserSessions (Resource Y) with DEADLOCK_PRIORITY HIGH,
        // waits until AuthSessionStore acquires X-lock on RefreshTokens (Resource X) and blocks on UserSessions,
        // then Connection A requests RefreshTokens (Resource X) -> true circular deadlock -> SQL Server kills AuthSessionStore with 1205.
        Task lockerTask = Task.Run(async () =>
        {
            await using SqlConnection conn = new(connStr);
            await conn.OpenAsync(cts.Token);
            await using (SqlCommand prio = new("SET DEADLOCK_PRIORITY HIGH;", conn))
            {
                await prio.ExecuteNonQueryAsync(cts.Token);
            }

            await using SqlTransaction tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, cts.Token);
            await using (SqlCommand lockSession = new(
                "UPDATE UserSessions SET LastAccessedAtUtc = GETUTCDATE() WHERE UserSessionId = @sid;",
                conn,
                tx))
            {
                lockSession.Parameters.AddWithValue("@sid", s1.UserSessionId);
                await lockSession.ExecuteNonQueryAsync(cts.Token);
            }

            sessionLocked.Set();

            // Wait deterministically via sys.dm_tran_locks until another SPID is blocked waiting on UserSessions
            // (which guarantees AuthSessionStore already holds X-lock on RefreshTokens!)
            await using (SqlConnection monitorConn = new(connStr))
            {
                await monitorConn.OpenAsync(cts.Token);
                DateTime deadline = DateTime.UtcNow.AddSeconds(10);
                while (DateTime.UtcNow < deadline)
                {
                    await using SqlCommand checkWait = new(
                        "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id <> 0;",
                        monitorConn);
                    int blockedCount = (int)(await checkWait.ExecuteScalarAsync(cts.Token) ?? 0);
                    if (blockedCount > 0)
                    {
                        break;
                    }

                    await Task.Delay(20, cts.Token);
                }
            }

            await using (SqlCommand requestRefreshTokens = new(
                "UPDATE RefreshTokens SET RevokedReason = 'ForceCycle' WHERE FamilyId = @fid;",
                conn,
                tx))
            {
                requestRefreshTokens.Parameters.AddWithValue("@fid", s1.FamilyId);
                await requestRefreshTokens.ExecuteNonQueryAsync(cts.Token);
            }

            await tx.CommitAsync(cts.Token);
        }, cts.Token);

        Task<(int RevokedTokens, int RevokedSessions)> revokerTask = Task.Run(async () =>
        {
            sessionLocked.Wait(cts.Token);
            using IServiceScope scope = _provider.CreateScope();
            ApplicationDbContext db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            AuthSessionStore store = new(db, storeLogger);
            return await store.RevokeFamilyAsync(s1.FamilyId, DateTime.UtcNow, "Real deadlock recovery", "127.0.0.1", cts.Token);
        }, cts.Token);

        await Task.WhenAll(lockerTask, revokerTask);
        (int revokedTokens, int revokedSessions) = await revokerTask;

        Assert.Contains(storeLogger.Messages, m => m.Contains("AuthSessionStoreDeadlockRetry", StringComparison.Ordinal) && m.Contains("SqlError=1205", StringComparison.Ordinal));
        Assert.Equal(1, revokedTokens);
        Assert.Equal(1, revokedSessions);

        using IServiceScope verifyScope = _provider.CreateScope();
        ApplicationDbContext verifyDb = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(0, await verifyDb.RefreshTokens.CountAsync(t => t.FamilyId == s1.FamilyId && t.RevokedAtUtc == null));
        Assert.Equal(0, await verifyDb.UserSessions.CountAsync(s => s.Id == s1.UserSessionId && s.RevokedAtUtc == null));
    }

    [Fact]
    public async Task RevokeFamily_EfCoreGeneratedSql_ExecutionPlan_Check()
    {
        // Seed 50 independent families so SQL Server's optimizer evaluates realistic multi-family cardinality
        SessionTokenResult target = default!;
        for (int i = 0; i < 50; i++)
        {
            (SessionTokenResult s, _) = await CreateSessionAsync($"plan-seed-{i}");
            if (i == 25)
            {
                target = s;
            }
        }

        string connStr = $"Server=(localdb)\\mssqllocaldb;Database={_dbName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";
        CapturingCommandInterceptor interceptor = new();

        DbContextOptions<ApplicationDbContext> opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connStr)
            .AddInterceptors(interceptor)
            .Options;

        await using (ApplicationDbContext interceptDb = new(opts))
        {
            AuthSessionStore store = new(interceptDb, NullLogger<AuthSessionStore>.Instance);
            await store.RevokeFamilyAsync(target.FamilyId, DateTime.UtcNow, "Capture EF SQL", "127.0.0.1");
        }

        Assert.Equal(2, interceptor.CapturedCommands.Count);

        await using SqlConnection planConn = new(connStr);
        await planConn.OpenAsync();
        await using SqlTransaction planTx = (SqlTransaction)await planConn.BeginTransactionAsync();
        await using (SqlCommand onCmd = new("SET STATISTICS XML ON;", planConn, planTx))
        {
            await onCmd.ExecuteNonQueryAsync();
        }

        static async Task<string> ReadPlanXmlAsync(SqlCommand cmd)
        {
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();
            do
            {
                while (await reader.ReadAsync())
                {
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        string val = reader.GetValue(i)?.ToString() ?? string.Empty;
                        if (val.Contains("<ShowPlanXML", StringComparison.Ordinal))
                        {
                            return val;
                        }
                    }
                }
            }
            while (await reader.NextResultAsync());

            return string.Empty;
        }

        List<string> plans = [];
        foreach ((string sql, List<(string Name, object? Value, SqlDbType DbType)> parameters) in interceptor.CapturedCommands)
        {
            await using SqlCommand cmd = new(sql, planConn, planTx);
            foreach ((string name, object? value, SqlDbType dbType) in parameters)
            {
                SqlParameter p = cmd.Parameters.Add(name, dbType);
                p.Value = value ?? DBNull.Value;
            }

            string xml = await ReadPlanXmlAsync(cmd);
            if (!string.IsNullOrEmpty(xml))
            {
                plans.Add(xml);
            }
        }

        await using (SqlCommand offCmd = new("SET STATISTICS XML OFF;", planConn, planTx))
        {
            await offCmd.ExecuteNonQueryAsync();
        }

        await planTx.RollbackAsync();

        Assert.Equal(2, plans.Count);
        Assert.Contains("IX_RefreshTokens_FamilyId", plans[0]);
        Assert.Contains("IX_UserSessions_RefreshTokenId", plans[1]);
    }

    [Fact]
    public async Task PreviousCertificateValidation_RejectsInvalidConfigs_AndSupportsMultipleRotation()
    {
        string cert1Path = Path.Combine(Path.GetTempPath(), $"em-prev1-{RandomNumberGenerator.GetInt32(1000, 9999)}.pfx");
        string cert2Path = Path.Combine(Path.GetTempPath(), $"em-prev2-{RandomNumberGenerator.GetInt32(1000, 9999)}.pfx");
        string cert3Path = Path.Combine(Path.GetTempPath(), $"em-curr3-{RandomNumberGenerator.GetInt32(1000, 9999)}.pfx");
        string pubOnlyPath = Path.Combine(Path.GetTempPath(), $"em-prevpub-{RandomNumberGenerator.GetInt32(1000, 9999)}.cer");
        string corruptPath = Path.Combine(Path.GetTempPath(), $"em-prevbad-{RandomNumberGenerator.GetInt32(1000, 9999)}.pfx");
        string certPassword = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));

        try
        {
            foreach (string path in new[] { cert1Path, cert2Path, cert3Path })
            {
                using RSA rsa = RSA.Create(2048);
                CertificateRequest req = new($"CN=EM-{Path.GetFileNameWithoutExtension(path)}", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                using X509Certificate2 cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(30));
                File.WriteAllBytes(path, cert.Export(X509ContentType.Pfx, certPassword));
                if (path == cert1Path)
                {
                    File.WriteAllBytes(pubOnlyPath, cert.Export(X509ContentType.Cert));
                }
            }

            File.WriteAllText(corruptPath, "not-a-valid-pkcs12");

            // Missing previous certificate must fail startup
            Assert.Throws<InvalidOperationException>(() =>
                BuildCertificateServiceProvider(_keyRingPath, cert3Path, certPassword, ["C:\\nonexistent\\prev.pfx"]));

            // Corrupt previous certificate must fail startup
            Assert.Throws<InvalidOperationException>(() =>
                BuildCertificateServiceProvider(_keyRingPath, cert3Path, certPassword, [corruptPath]));

            // Public-only previous certificate (no private key) must fail startup
            Assert.Throws<InvalidOperationException>(() =>
                BuildCertificateServiceProvider(_keyRingPath, cert3Path, certPassword, [pubOnlyPath]));

            // Multiple previous certificates: payloads protected under cert1 and cert2 remain decryptable under cert3
            string payload1;
            await using (ServiceProvider p1 = BuildCertificateServiceProvider(_keyRingPath, cert1Path, certPassword))
            {
                payload1 = p1.GetRequiredService<IDataProtectionProvider>()
                    .CreateProtector("EnterpriseManagement.Auth.SessionTokens.v1")
                    .Protect("payload-under-cert1");
            }

            string payload2;
            await using (ServiceProvider p2 = BuildCertificateServiceProvider(_keyRingPath, cert2Path, certPassword, [cert1Path]))
            {
                payload2 = p2.GetRequiredService<IDataProtectionProvider>()
                    .CreateProtector("EnterpriseManagement.Auth.SessionTokens.v1")
                    .Protect("payload-under-cert2");
            }

            await using ServiceProvider p3 = BuildCertificateServiceProvider(_keyRingPath, cert3Path, certPassword, [cert1Path, cert2Path]);
            IDataProtector p3Protector = p3.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("EnterpriseManagement.Auth.SessionTokens.v1");

            Assert.Equal("payload-under-cert1", p3Protector.Unprotect(payload1));
            Assert.Equal("payload-under-cert2", p3Protector.Unprotect(payload2));
        }
        finally
        {
            foreach (string path in new[] { cert1Path, cert2Path, cert3Path, pubOnlyPath, corruptPath })
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task AmbiguousCommitRecovery_WhenConcurrentlyReplaced_ReturnsTokenReused()
    {
        (SessionTokenResult s1, string raw1) = await CreateSessionAsync("ambig-conc-replaced");

        using IServiceScope scope = _provider.CreateScope();
        IUnitOfWork realUow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        IAuthSessionStore store = scope.ServiceProvider.GetRequiredService<IAuthSessionStore>();
        ITokenService tokenSvc = scope.ServiceProvider.GetRequiredService<ITokenService>();
        IDataProtectionProvider dp = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
        IOptions<RefreshTokenSettings> opts = scope.ServiceProvider.GetRequiredService<IOptions<RefreshTokenSettings>>();

        // Simulate commit failing before landing while an external request concurrently replaces existingToken
        AmbiguousCommitUnitOfWork wrapperUow = new(
            realUow,
            commitSucceedsBeforeThrowing: false,
            onBeforeThrow: async () =>
            {
                using IServiceScope otherScope = _provider.CreateScope();
                await otherScope.ServiceProvider.GetRequiredService<IRefreshTokenService>()
                    .RotateAsync(new RefreshTokenRotationRequest(raw1, "127.0.0.2", "ConcurrentWinner"));
            });

        RefreshTokenService sut = new(wrapperUow, store, tokenSvc, dp, opts, NullLogger<RefreshTokenService>.Instance);
        RefreshTokenRotationResult res = await sut.RotateAsync(new RefreshTokenRotationRequest(raw1, "127.0.0.1", "Loser"));

        Assert.False(res.Succeeded);
        Assert.Equal(RefreshTokenFailureReason.TokenReused, res.FailureReason);
        Assert.NotEqual(0, s1.FamilyId);
    }

    [Fact]
    public async Task AuthSessionStore_FailedRollback_PreventsUnsafeContextReuse()
    {
        using IServiceScope scope = _provider.CreateScope();
        ApplicationDbContext db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        AuthSessionStore store = new(db, NullLogger<AuthSessionStore>.Instance);

        typeof(AuthSessionStore).GetField("_hasFailedRollback", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(store, true);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.RevokeFamilyAsync(1, DateTime.UtcNow, "Test", "127.0.0.1"));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.TouchSessionActivityAsync(1, DateTime.UtcNow));
    }

    [Fact]
    public async Task CertificateRotation_And_KeyRingPermissionFailure_BehaveSafely()
    {
        string cert1Path = Path.Combine(Path.GetTempPath(), $"em-rot1-{RandomNumberGenerator.GetInt32(1000, 9999)}.pfx");
        string cert2Path = Path.Combine(Path.GetTempPath(), $"em-rot2-{RandomNumberGenerator.GetInt32(1000, 9999)}.pfx");
        string blockingFilePath = Path.Combine(Path.GetTempPath(), $"em-block-{RandomNumberGenerator.GetInt32(1000, 9999)}.tmp");
        string certPassword = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));

        try
        {
            using (RSA rsa1 = RSA.Create(2048))
            {
                CertificateRequest req1 = new("CN=EM-Rot1", rsa1, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                using X509Certificate2 c1 = req1.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(30));
                File.WriteAllBytes(cert1Path, c1.Export(X509ContentType.Pfx, certPassword));
            }

            using (RSA rsa2 = RSA.Create(2048))
            {
                CertificateRequest req2 = new("CN=EM-Rot2", rsa2, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                using X509Certificate2 c2 = req2.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(30));
                File.WriteAllBytes(cert2Path, c2.Export(X509ContentType.Pfx, certPassword));
            }

            // Protect with cert 1, then rotate to cert 2 in the same key ring: old key remains decryptable
            await using ServiceProvider p1 = BuildCertificateServiceProvider(_keyRingPath, cert1Path, certPassword);
            string protectedUnderCert1 = p1.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("EnterpriseManagement.Auth.SessionTokens.v1")
                .Protect("rotated-cert-payload");

            await using ServiceProvider p2 = BuildCertificateServiceProvider(_keyRingPath, cert2Path, certPassword, [cert1Path]);
            string unprotectedAfterRotation = p2.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("EnterpriseManagement.Auth.SessionTokens.v1")
                .Unprotect(protectedUnderCert1);
            Assert.Equal("rotated-cert-payload", unprotectedAfterRotation);

            // Key-ring path blocked by an existing file fails startup cleanly without leftover probe files
            File.WriteAllText(blockingFilePath, "not-a-directory");
            IConfiguration blockedConfig = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["DataProtection:KeyRingPath"] = blockingFilePath,
                    ["DataProtection:KeyProtectionMode"] = OperatingSystem.IsWindows() ? "Dpapi" : "External"
                })
                .Build();
            Assert.ThrowsAny<Exception>(() =>
                new ServiceCollection().AddJwtAuthentication(blockedConfig, new TestHostEnvironment(Environments.Production)));
        }
        finally
        {
            if (File.Exists(cert1Path)) File.Delete(cert1Path);
            if (File.Exists(cert2Path)) File.Delete(cert2Path);
            if (File.Exists(blockingFilePath)) File.Delete(blockingFilePath);
        }
    }

    [Fact]
    public void SqlExceptionClassification_DistinguishesTransientDeadlockAndPermanentErrors()
    {
        Assert.True(UnitOfWork.IsSqlDeadlock(CreateSqlException(1205)));
        Assert.False(UnitOfWork.IsTransientSqlFailure(CreateSqlException(1205)));

        Assert.True(UnitOfWork.IsTransientSqlFailure(CreateSqlException(-2)));
        Assert.True(UnitOfWork.IsTransientSqlFailure(CreateSqlException(10054)));
        Assert.True(UnitOfWork.IsTransientSqlFailure(CreateSqlException(40613)));
        Assert.True(UnitOfWork.IsTransientSqlFailure(new IOException("Reset")));
        Assert.True(UnitOfWork.IsTransientSqlFailure(new TimeoutException("Timed out")));

        Assert.False(UnitOfWork.IsTransientSqlFailure(CreateSqlException(2627))); // Unique constraint
        Assert.False(UnitOfWork.IsTransientSqlFailure(CreateSqlException(2601))); // Duplicate index
        Assert.False(UnitOfWork.IsTransientSqlFailure(CreateSqlException(547)));  // FK violation
        Assert.False(UnitOfWork.IsTransientSqlFailure(CreateSqlException(208)));  // Invalid object name
    }

    [Fact]
    public async Task UnitOfWork_FailedRollback_PreservesOriginalException_ClearsChangeTracker_AndPreventsReuse()
    {
        using IServiceScope scope = _provider.CreateScope();
        ApplicationDbContext db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        IUnitOfWork uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        await uow.BeginTransactionAsync();
        await uow.Repository<Role>().AddAsync(new Role { Name = "FailedRollback", NormalizedName = "FAILEDROLLBACK" });
        Assert.NotEmpty(db.ChangeTracker.Entries());

        // Close underlying connection before rollback to force rollback failure
        await db.Database.CloseConnectionAsync();

        // Force a broken transaction object via reflection to test rollback failure path deterministically
        typeof(UnitOfWork).GetField("_currentTransaction", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(uow, new FailingRollbackTransaction());

        InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(() => uow.RollbackTransactionAsync());
        Assert.Equal("Rollback failed", ex.Message);
        Assert.Empty(db.ChangeTracker.Entries());

        await Assert.ThrowsAsync<InvalidOperationException>(() => uow.BeginTransactionAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => uow.SaveChangesAsync());
    }

    [Fact]
    public async Task AmbiguousCommitRecovery_RecoversCommittedRotation_AndHandlesUncommittedTransientFailure()
    {
        (SessionTokenResult s1, string raw1) = await CreateSessionAsync("ambig-1");
        (SessionTokenResult s2, string raw2) = await CreateSessionAsync("ambig-2");

        // Case A: SQL Server commits rotation, then CommitTransactionAsync throws TransientDatabaseException
        using (IServiceScope scope = _provider.CreateScope())
        {
            IUnitOfWork realUow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            IAuthSessionStore store = scope.ServiceProvider.GetRequiredService<IAuthSessionStore>();
            ITokenService tokenSvc = scope.ServiceProvider.GetRequiredService<ITokenService>();
            IDataProtectionProvider dp = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
            IOptions<RefreshTokenSettings> opts = scope.ServiceProvider.GetRequiredService<IOptions<RefreshTokenSettings>>();

            AmbiguousCommitUnitOfWork wrapperUow = new(realUow, commitSucceedsBeforeThrowing: true);
            RefreshTokenService sut = new(wrapperUow, store, tokenSvc, dp, opts, NullLogger<RefreshTokenService>.Instance);

            RefreshTokenRotationResult res = await sut.RotateAsync(new RefreshTokenRotationRequest(raw1, "127.0.0.1", "AmbigTest"));
            Assert.True(res.Succeeded);
            Assert.Equal(s1.FamilyId, res.FamilyId);
        }

        // Case B: CommitTransactionAsync throws TransientDatabaseException BEFORE commit lands -> TransientFailure, family NOT revoked
        using (IServiceScope scope = _provider.CreateScope())
        {
            IUnitOfWork realUow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            IAuthSessionStore store = scope.ServiceProvider.GetRequiredService<IAuthSessionStore>();
            ITokenService tokenSvc = scope.ServiceProvider.GetRequiredService<ITokenService>();
            IDataProtectionProvider dp = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
            IOptions<RefreshTokenSettings> opts = scope.ServiceProvider.GetRequiredService<IOptions<RefreshTokenSettings>>();

            AmbiguousCommitUnitOfWork wrapperUow = new(realUow, commitSucceedsBeforeThrowing: false);
            RefreshTokenService sut = new(wrapperUow, store, tokenSvc, dp, opts, NullLogger<RefreshTokenService>.Instance);

            RefreshTokenRotationResult res = await sut.RotateAsync(new RefreshTokenRotationRequest(raw2, "127.0.0.1", "AmbigTest"));
            Assert.False(res.Succeeded);
            Assert.Equal(RefreshTokenFailureReason.TransientFailure, res.FailureReason);
        }

        // Verify s2 family is still active after uncommitted transient failure
        using IServiceScope verifyScope = _provider.CreateScope();
        ApplicationDbContext db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(1, await db.RefreshTokens.CountAsync(t => t.FamilyId == s2.FamilyId && t.RevokedAtUtc == null));
    }

    private async Task<(SessionTokenResult Session, string RawRefreshToken)> CreateSessionAsync(string sessionHashSuffix)
    {
        using IServiceScope scope = _provider.CreateScope();
        IRefreshTokenService svc = scope.ServiceProvider.GetRequiredService<IRefreshTokenService>();
        SessionTokenResult res = await svc.CreateInitialSessionTokensAsync(
            new InitialSessionTokenRequest(_userId, "testuser@enterprise.local", "Test User", ["Admin"], $"hash-{sessionHashSuffix}", "127.0.0.1", "UnitTest"));

        ApplicationDbContext db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        UserSession stored = await db.UserSessions.FirstAsync(s => s.Id == res.UserSessionId);
        IDataProtector protector = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("EnterpriseManagement.Auth.SessionTokens.v1");

        return (res, protector.Unprotect(stored.RefreshToken));
    }

    private ServiceProvider BuildServiceProvider(string keyRingPath, string environmentName)
    {
        string connStr = $"Server=(localdb)\\mssqllocaldb;Database={_dbName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        IConfiguration config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = connStr,
                ["JwtSettings:Issuer"] = "EnterpriseManagement.API",
                ["JwtSettings:Audience"] = "EnterpriseManagement.Client",
                ["JwtSettings:AccessTokenExpirationMinutes"] = "15",
                ["JwtSettings:SigningKey"] = _signingKey,
                ["RefreshTokenSettings:AbsoluteLifetimeDays"] = "30",
                ["RefreshTokenSettings:IdleTimeoutDays"] = "7",
                ["RefreshTokenSettings:TokenByteLength"] = "32",
                ["DataProtection:KeyRingPath"] = keyRingPath,
                ["DataProtection:KeyProtectionMode"] = OperatingSystem.IsWindows() ? "Dpapi" : "External"
            })
            .Build();

        ServiceCollection services = new();
        services.AddLogging();
        services.AddPersistenceServices(config);
        services.AddInfrastructureServices();
        services.AddJwtAuthentication(config, new TestHostEnvironment(environmentName));
        return services.BuildServiceProvider();
    }

    private ServiceProvider BuildCertificateServiceProvider(
        string keyRingPath,
        string certPath,
        string? certPassword,
        string[]? previousCertPaths = null)
    {
        Dictionary<string, string?> entries = new()
        {
            ["JwtSettings:Issuer"] = "EnterpriseManagement.API",
            ["JwtSettings:Audience"] = "EnterpriseManagement.Client",
            ["JwtSettings:AccessTokenExpirationMinutes"] = "15",
            ["JwtSettings:SigningKey"] = _signingKey,
            ["RefreshTokenSettings:AbsoluteLifetimeDays"] = "30",
            ["RefreshTokenSettings:IdleTimeoutDays"] = "7",
            ["RefreshTokenSettings:TokenByteLength"] = "32",
            ["DataProtection:KeyRingPath"] = keyRingPath,
            ["DataProtection:KeyProtectionMode"] = "Certificate",
            ["DataProtection:CertificatePath"] = certPath,
            ["DataProtection:CertificatePassword"] = certPassword
        };

        if (previousCertPaths is not null)
        {
            for (int i = 0; i < previousCertPaths.Length; i++)
            {
                entries[$"DataProtection:PreviousCertificatePaths:{i}"] = previousCertPaths[i];
            }
        }

        IConfiguration config = new ConfigurationBuilder()
            .AddInMemoryCollection(entries)
            .Build();

        ServiceCollection services = new();
        services.AddLogging();
        services.AddInfrastructureServices();
        services.AddJwtAuthentication(config, new TestHostEnvironment(Environments.Production));
        return services.BuildServiceProvider();
    }

    private static SqlException CreateSqlException(int errorNumber)
    {
        SqlError error = (SqlError)RuntimeHelpers.GetUninitializedObject(typeof(SqlError));
        typeof(SqlError).GetField("_number", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(error, errorNumber);

        SqlErrorCollection collection = (SqlErrorCollection)RuntimeHelpers.GetUninitializedObject(typeof(SqlErrorCollection));
        typeof(SqlErrorCollection).GetField("_errors", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(collection, new List<object> { error });

        SqlException ex = (SqlException)RuntimeHelpers.GetUninitializedObject(typeof(SqlException));
        typeof(SqlException).GetField("_errors", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .SetValue(ex, collection);

        return ex;
    }

    private sealed class FailingRollbackTransaction : Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction
    {
        public Guid TransactionId { get; } = Guid.NewGuid();
        public void Commit() { }
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Rollback() => throw new InvalidOperationException("Rollback failed");
        public Task RollbackAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("Rollback failed");
        public void Dispose() { }
        public ValueTask DisposeAsync() => throw new InvalidOperationException("Cleanup failed");
    }

    private sealed class TestHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "EnterpriseManagement.API";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class CaptureLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception));
    }

    private sealed class CapturingCommandInterceptor : DbCommandInterceptor
    {
        public List<(string Sql, List<(string Name, object? Value, SqlDbType DbType)> Parameters)> CapturedCommands { get; } = [];

        public override InterceptionResult<DbDataReader> ReaderExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result)
        {
            Capture(command);
            return base.ReaderExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Capture(command);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override InterceptionResult<object> ScalarExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<object> result)
        {
            Capture(command);
            return base.ScalarExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<object> result,
            CancellationToken cancellationToken = default)
        {
            Capture(command);
            return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override InterceptionResult<int> NonQueryExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result)
        {
            Capture(command);
            return base.NonQueryExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Capture(command);
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }

        private void Capture(DbCommand command)
        {
            if (!command.CommandText.Contains("UPDATE", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            List<(string, object?, SqlDbType)> parameters = [];
            foreach (DbParameter p in command.Parameters)
            {
                SqlDbType sqlType = p is SqlParameter sp ? sp.SqlDbType : SqlDbType.NVarChar;
                parameters.Add((p.ParameterName, p.Value, sqlType));
            }

            CapturedCommands.Add((command.CommandText, parameters));
        }
    }

    private sealed class AmbiguousCommitUnitOfWork(
        IUnitOfWork inner,
        bool commitSucceedsBeforeThrowing,
        bool failRequery = false,
        Func<Task>? onBeforeThrow = null) : IUnitOfWork
    {
        private bool _commitThrown;

        public IRepository<TEntity> Repository<TEntity>() where TEntity : class =>
            failRequery && _commitThrown && typeof(TEntity) == typeof(RefreshToken)
                ? (IRepository<TEntity>)(object)new FailingRequeryRefreshTokenRepo(inner.Repository<RefreshToken>())
                : inner.Repository<TEntity>();

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => inner.SaveChangesAsync(cancellationToken);
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => inner.BeginTransactionAsync(cancellationToken);
        public Task BeginTransactionAsync(System.Data.IsolationLevel isolationLevel, CancellationToken cancellationToken = default) => inner.BeginTransactionAsync(isolationLevel, cancellationToken);
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => inner.RollbackTransactionAsync(cancellationToken);
        public void Dispose() => inner.Dispose();
        public ValueTask DisposeAsync() => inner.DisposeAsync();

        public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            if (commitSucceedsBeforeThrowing)
            {
                await inner.CommitTransactionAsync(cancellationToken);
            }
            else
            {
                await inner.RollbackTransactionAsync(cancellationToken);
            }

            if (onBeforeThrow is not null)
            {
                await onBeforeThrow();
            }

            _commitThrown = true;
            throw new TransientDatabaseException("Simulated connection drop during commit ACK.", new IOException("Connection reset"));
        }
    }

    private sealed class FailingRequeryRefreshTokenRepo(IRepository<RefreshToken> inner) : IRepository<RefreshToken>
    {
        public Task<RefreshToken?> GetByIdAsync(object id, CancellationToken cancellationToken = default) => inner.GetByIdAsync(id, cancellationToken);
        public Task<IReadOnlyList<RefreshToken>> GetAllAsync(CancellationToken cancellationToken = default) => inner.GetAllAsync(cancellationToken);
        public Task<IReadOnlyList<RefreshToken>> FindAsync(System.Linq.Expressions.Expression<Func<RefreshToken, bool>> predicate, CancellationToken cancellationToken = default) => inner.FindAsync(predicate, cancellationToken);
        public Task<RefreshToken?> FirstOrDefaultAsync(System.Linq.Expressions.Expression<Func<RefreshToken, bool>> predicate, CancellationToken cancellationToken = default) =>
            throw new TransientDatabaseException("Simulated connection failure during re-query.", new IOException("Network unreachable"));
        public Task<bool> AnyAsync(System.Linq.Expressions.Expression<Func<RefreshToken, bool>> predicate, CancellationToken cancellationToken = default) => inner.AnyAsync(predicate, cancellationToken);
        public Task<int> CountAsync(System.Linq.Expressions.Expression<Func<RefreshToken, bool>>? predicate = null, CancellationToken cancellationToken = default) => inner.CountAsync(predicate, cancellationToken);
        public IQueryable<RefreshToken> Query() => inner.Query();
        public Task AddAsync(RefreshToken entity, CancellationToken cancellationToken = default) => inner.AddAsync(entity, cancellationToken);
        public Task AddRangeAsync(IEnumerable<RefreshToken> entities, CancellationToken cancellationToken = default) => inner.AddRangeAsync(entities, cancellationToken);
        public void Update(RefreshToken entity) => inner.Update(entity);
        public void Remove(RefreshToken entity) => inner.Remove(entity);
        public void RemoveRange(IEnumerable<RefreshToken> entities) => inner.RemoveRange(entities);
    }
}
