namespace CommerceAPI.Application.Interfaces.Security;

public interface ICurrentUserService

{
    int? UserId { get; }

    string? Email { get; }

    string? Role { get; }

    bool IsAuthenticated { get; }

    bool IsInRole(string role);

    bool HasPermission(string permission);
}