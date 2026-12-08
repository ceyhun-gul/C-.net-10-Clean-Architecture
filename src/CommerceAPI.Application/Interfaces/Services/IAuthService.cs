using CommerceAPI.Application.DTOs.Auth;

namespace CommerceAPI.Application.Interfaces.Services;

public interface IAuthService
{
    Task<UserResponseDto?> RegisterAsync(RegisterDto dto);

    Task<LoginResult?> LoginAsync(LoginDto dto);

    Task<LoginResult?> RefreshAsync(string refreshToken);

    Task LogoutAsync(string refreshToken);
}