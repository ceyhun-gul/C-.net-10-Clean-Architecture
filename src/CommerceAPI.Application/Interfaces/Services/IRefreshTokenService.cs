namespace CommerceAPI.Application.Interfaces.Security;

public interface IRefreshTokenService
{
    string GenerateToken();

    string HashToken(string token);

    DateTime GetExpirationDate();
}