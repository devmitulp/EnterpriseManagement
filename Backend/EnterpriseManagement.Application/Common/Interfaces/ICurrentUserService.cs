namespace EnterpriseManagement.Application.Common.Interfaces;

/// <summary>
/// Provides access to the authenticated user's identity, roles, and permission claims.
/// </summary>
public interface ICurrentUserService
{
    string? UserId { get; }

    string? Email { get; }

    bool IsAuthenticated { get; }

    IReadOnlyCollection<string> Roles { get; }

    bool IsInRole(string role);

    bool HasPermission(string permission);
}
