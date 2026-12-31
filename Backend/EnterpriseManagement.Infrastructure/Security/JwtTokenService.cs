using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using EnterpriseManagement.Application.Common.Interfaces.Auth;
using EnterpriseManagement.Application.Common.Models.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EnterpriseManagement.Infrastructure.Security;

/// <summary>
/// Generates HS256-signed JWT access tokens using <see cref="JwtSettings"/>.
/// </summary>
public sealed class JwtTokenService : ITokenService
{
    private const int MinimumSigningKeyBytes = 32;
    private const int RequiredAccessTokenExpirationMinutes = 15;

    private readonly JwtSettings _jwtSettings;

    public JwtTokenService(IOptions<JwtSettings> jwtOptions)
    {
        ArgumentNullException.ThrowIfNull(jwtOptions);
        ArgumentNullException.ThrowIfNull(jwtOptions.Value);
        _jwtSettings = jwtOptions.Value;
    }

    public AccessTokenResult GenerateAccessToken(AccessTokenRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.UserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Email);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.DisplayName);
        ArgumentNullException.ThrowIfNull(request.Roles);

        byte[] signingKeyBytes = GetValidatedSigningKeyBytes();

        DateTime utcNow = DateTime.UtcNow;
        DateTime expiresAtUtc = utcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes);
        string tokenId = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        long issuedAtUnix = new DateTimeOffset(utcNow).ToUnixTimeSeconds();

        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Sub, request.UserId.ToString(CultureInfo.InvariantCulture)),
            new(JwtRegisteredClaimNames.Jti, tokenId),
            new(JwtRegisteredClaimNames.Email, request.Email.Trim()),
            new(JwtRegisteredClaimNames.Name, request.DisplayName.Trim()),
            new(JwtRegisteredClaimNames.Iat, issuedAtUnix.ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)
        ];

        foreach (string role in request.Roles)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                throw new ArgumentException("Assigned role names cannot be null or whitespace.", nameof(request));
            }

            claims.Add(new Claim("role", role.Trim()));
        }

        SymmetricSecurityKey securityKey = new(signingKeyBytes);
        SigningCredentials signingCredentials = new(securityKey, SecurityAlgorithms.HmacSha256);

        JwtSecurityToken token = new(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            notBefore: utcNow,
            expires: expiresAtUtc,
            signingCredentials: signingCredentials);

        string serializedToken = new JwtSecurityTokenHandler().WriteToken(token);

        return new AccessTokenResult(serializedToken, expiresAtUtc, tokenId);
    }

    private byte[] GetValidatedSigningKeyBytes()
    {
        if (string.IsNullOrWhiteSpace(_jwtSettings.Issuer) ||
            string.IsNullOrWhiteSpace(_jwtSettings.Audience) ||
            _jwtSettings.AccessTokenExpirationMinutes != RequiredAccessTokenExpirationMinutes ||
            string.IsNullOrWhiteSpace(_jwtSettings.SigningKey))
        {
            throw new InvalidOperationException("JwtSettings configuration is invalid or incomplete.");
        }

        byte[] keyBytes;
        try
        {
            keyBytes = Convert.FromBase64String(_jwtSettings.SigningKey);
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException("JwtSettings:SigningKey must be valid Base64.", ex);
        }

        if (keyBytes.Length < MinimumSigningKeyBytes)
        {
            throw new InvalidOperationException(
                $"JwtSettings:SigningKey must decode to at least {MinimumSigningKeyBytes} bytes.");
        }

        return keyBytes;
    }
}
