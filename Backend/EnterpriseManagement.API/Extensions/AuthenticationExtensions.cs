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

        if (OperatingSystem.IsWindows())
        {
            dataProtection.ProtectKeysWithDpapi(protectToLocalMachine: true);
        }
    }
}
