using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using EnterpriseManagement.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EnterpriseManagement.API.Extensions;

/// <summary>
/// Configures JWT settings binding, Bearer authentication, and authorization services.
/// </summary>
public static class AuthenticationExtensions
{
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .ValidateOnStart();

        services.AddOptions<RefreshTokenSettings>()
            .Bind(configuration.GetSection(RefreshTokenSettings.SectionName))
            .ValidateOnStart();

        ConfigureDataProtection(services, configuration, environment);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((options, jwtOptions) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = CreateTokenValidationParameters(jwtOptions.Value);
            });

        services.AddAuthorization();

        return services;
    }

    public static TokenValidationParameters CreateTokenValidationParameters(JwtSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        byte[] signingKeyBytes = Convert.FromBase64String(settings.SigningKey);

        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = settings.Issuer,
            ValidateAudience = true,
            ValidAudience = settings.Audience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            RequireSignedTokens = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    }

    private static void ConfigureDataProtection(
        IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        IDataProtectionBuilder dataProtection = services.AddDataProtection()
            .SetApplicationName("EnterpriseManagement")
            .SetDefaultKeyLifetime(TimeSpan.FromDays(90));

        string? configuredPath = configuration["DataProtection:KeyRingPath"];
        string keyRingPath;

        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "DataProtection:KeyRingPath must be configured in non-Development environments for persistent shared key storage.");
            }

            keyRingPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "EnterpriseManagement",
                "DataProtectionKeys");
        }
        else
        {
            keyRingPath = configuredPath.Trim();
        }

        DirectoryInfo keyRingDirectory = Directory.CreateDirectory(keyRingPath);
        ValidateKeyRingDirectoryWritable(keyRingDirectory);
        dataProtection.PersistKeysToFileSystem(keyRingDirectory);

        string protectionMode = configuration["DataProtection:KeyProtectionMode"]?.Trim()
            ?? (OperatingSystem.IsWindows() ? "Dpapi" : string.Empty);

        if (environment.IsDevelopment() && string.IsNullOrWhiteSpace(protectionMode))
        {
            return;
        }

        switch (protectionMode.ToUpperInvariant())
        {
            case "DPAPI":
                if (!OperatingSystem.IsWindows())
                {
                    throw new InvalidOperationException(
                        "DataProtection:KeyProtectionMode 'Dpapi' is supported only on single-machine Windows hosts. " +
                        "Configure 'Certificate' (cross-instance/Linux) or 'External' with host/KMS encryption.");
                }

                dataProtection.ProtectKeysWithDpapi(protectToLocalMachine: true);
                break;

            case "CERTIFICATE":
                string? certPath = configuration["DataProtection:CertificatePath"];
                string? certPassword = configuration["DataProtection:CertificatePassword"];
                X509Certificate2 primaryCert = LoadAndValidateCertificate(
                    certPath,
                    certPassword,
                    requireNotExpired: true,
                    settingName: "DataProtection:CertificatePath");

                List<X509Certificate2> previousCerts = [];
                string[]? previousCertPaths = configuration
                    .GetSection("DataProtection:PreviousCertificatePaths")
                    .Get<string[]>();

                if (previousCertPaths is { Length: > 0 })
                {
                    string? prevPassword = configuration["DataProtection:PreviousCertificatePassword"] ?? certPassword;
                    try
                    {
                        foreach (string prevPath in previousCertPaths)
                        {
                            X509Certificate2 prevCert = LoadAndValidateCertificate(
                                prevPath,
                                prevPassword,
                                requireNotExpired: false,
                                settingName: "DataProtection:PreviousCertificatePaths");
                            previousCerts.Add(prevCert);
                        }
                    }
                    catch
                    {
                        primaryCert.Dispose();
                        foreach (X509Certificate2 loaded in previousCerts)
                        {
                            loaded.Dispose();
                        }

                        throw;
                    }
                }

                dataProtection.ProtectKeysWithCertificate(primaryCert);
                if (previousCerts.Count > 0)
                {
                    dataProtection.UnprotectKeysWithAnyCertificate([.. previousCerts]);
                }

                break;

            case "EXTERNAL":
                bool externalConfirmed = bool.TryParse(
                    configuration["DataProtection:ExternalKeyEncryptionConfirmed"],
                    out bool parsed) && parsed;

                if (!externalConfirmed)
                {
                    throw new InvalidOperationException(
                        "DataProtection:KeyProtectionMode 'External' does not encrypt keys in-process; " +
                        "set DataProtection:ExternalKeyEncryptionConfirmed=true only when KMS/volume-level encryption is enforced.");
                }

                break;

            default:
                throw new InvalidOperationException(
                    "DataProtection:KeyProtectionMode must be 'Dpapi', 'Certificate', or 'External' in non-Development environments.");
        }
    }

    private static X509Certificate2 LoadAndValidateCertificate(
        string? certPath,
        string? certPassword,
        bool requireNotExpired,
        string settingName)
    {
        if (string.IsNullOrWhiteSpace(certPath) || !File.Exists(certPath))
        {
            throw new InvalidOperationException(
                $"{settingName} must point to an existing PKCS#12 certificate file.");
        }

        X509Certificate2 certificate;
        try
        {
            certificate = X509CertificateLoader.LoadPkcs12FromFile(certPath, certPassword);
        }
        catch (CryptographicException ex)
        {
            throw new InvalidOperationException(
                $"Failed to load the Data Protection certificate from {settingName}.",
                ex);
        }

        if (!certificate.HasPrivateKey)
        {
            certificate.Dispose();
            throw new InvalidOperationException(
                $"The Data Protection certificate configured in {settingName} does not contain a private key.");
        }

        if (requireNotExpired)
        {
            DateTime utcNow = DateTime.UtcNow;
            if (utcNow < certificate.NotBefore.ToUniversalTime() || utcNow > certificate.NotAfter.ToUniversalTime())
            {
                certificate.Dispose();
                throw new InvalidOperationException(
                    $"The Data Protection certificate configured in {settingName} is expired or not yet valid.");
            }
        }

        return certificate;
    }

    private static void ValidateKeyRingDirectoryWritable(DirectoryInfo directory)
    {
        string probeFile = Path.Combine(
            directory.FullName,
            $".dp-write-probe-{Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8))}");

        try
        {
            using FileStream stream = new(probeFile, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            stream.WriteByte(0);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException(
                $"DataProtection:KeyRingPath '{directory.FullName}' is not writable by the application process.",
                ex);
        }
        finally
        {
            if (File.Exists(probeFile))
            {
                File.Delete(probeFile);
            }
        }
    }
}
