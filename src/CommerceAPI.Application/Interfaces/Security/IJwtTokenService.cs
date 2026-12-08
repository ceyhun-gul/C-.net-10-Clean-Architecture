using CommerceAPI.Domain.Entities;

namespace CommerceAPI.Application.Interfaces.Security;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) GenerateAccessToken(User user);
}