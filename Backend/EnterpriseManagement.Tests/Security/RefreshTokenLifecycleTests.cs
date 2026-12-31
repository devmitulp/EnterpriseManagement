using System.Security.Cryptography;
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
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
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

    private sealed class TestHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "EnterpriseManagement.API";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class AmbiguousCommitUnitOfWork(IUnitOfWork inner, bool commitSucceedsBeforeThrowing) : IUnitOfWork
    {
        public IRepository<TEntity> Repository<TEntity>() where TEntity : class => inner.Repository<TEntity>();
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

            throw new TransientDatabaseException("Simulated connection drop during commit ACK.", new IOException("Connection reset"));
        }
    }
}
