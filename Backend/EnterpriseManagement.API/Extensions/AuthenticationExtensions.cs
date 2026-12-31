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
                        "Configure 'Certificate' (cross-instance/Linux) or 'External' (KMS/encrypted volume).");
                }

                dataProtection.ProtectKeysWithDpapi(protectToLocalMachine: true);
                break;

            case "CERTIFICATE":
                string? certPath = configuration["DataProtection:CertificatePath"];
                if (string.IsNullOrWhiteSpace(certPath) || !File.Exists(certPath))
                {
                    throw new InvalidOperationException(
                        "DataProtection:CertificatePath must point to a valid PKCS#12 certificate file when KeyProtectionMode is 'Certificate'.");
                }

                string? certPassword = configuration["DataProtection:CertificatePassword"];
                X509Certificate2 certificate = X509CertificateLoader.LoadPkcs12FromFile(certPath, certPassword);
                dataProtection.ProtectKeysWithCertificate(certificate);
                break;

            case "EXTERNAL":
                break;

            default:
                throw new InvalidOperationException(
                    "DataProtection:KeyProtectionMode must be 'Dpapi', 'Certificate', or 'External' in non-Development environments.");
        }
    }
}
