namespace CommerceAPI.Application.DTOs.Auth;

public class LoginResult
{
    public AuthResponseDto Response { get; set; } = new();

    public string RefreshToken { get; set; } = string.Empty;

    public DateTime RefreshTokenExpiresAt { get; set; }
}