using System.Security.Claims;
using CommerceAPI.Application.Interfaces.Security;
using CommerceAPI.Domain.Constants;

namespace CommerceAPI.Api.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User =>
        _httpContextAccessor.HttpContext?.User;

    public int? UserId =>
        int.TryParse(User?.FindFirstValue("sub"), out var id)
            ? id
            : null;

    public string? Email =>
        User?.FindFirstValue("email");

    public string? Role =>
        User?.FindFirstValue(ClaimTypes.Role);

    public bool IsAuthenticated =>
        User?.Identity?.IsAuthenticated ?? false;

    public bool IsInRole(string role)
    {
        return User?.IsInRole(role) ?? false;
    }

    public bool HasPermission(string permission)
    {
        return User?.HasClaim(
            Permissions.ClaimType, permission) ?? false;
    }
}