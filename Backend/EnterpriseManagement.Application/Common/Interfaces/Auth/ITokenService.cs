using EnterpriseManagement.Application.Common.Models.Auth;

namespace EnterpriseManagement.Application.Common.Interfaces.Auth;

/// <summary>
/// Generates signed JWT access tokens for authenticated enterprise users.
/// </summary>
public interface ITokenService
{
    AccessTokenResult GenerateAccessToken(AccessTokenRequest request);
}
