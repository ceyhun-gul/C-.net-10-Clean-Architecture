using System.Security.Cryptography;
using System.Text;
using CommerceAPI.Application.Interfaces.Security;
using Microsoft.Extensions.Options;

namespace CommerceAPI.Infrastructure.Security;

public class RefreshTokenService : IRefreshTokenService
{
    private readonly JwtSettings _jwtSettings;

    public RefreshTokenService(IOptions<JwtSettings> jwtSettings)

    {
        _jwtSettings = jwtSettings.Value;
    }

    public DateTime GetExpirationDate()

    {
        return DateTime.UtcNow
            .AddDays(_jwtSettings.RefreshTokenExpirationDays);
    }

    public string GenerateToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);

        return Convert.ToBase64String(randomBytes);
    }

    public string HashToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);

        var hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash);
    }
}