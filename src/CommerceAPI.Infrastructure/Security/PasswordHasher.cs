using CommerceAPI.Application.Interfaces.Security;
using CommerceAPI.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace CommerceAPI.Infrastructure.Security;

public class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password)
    {
        return _hasher.HashPassword(new User(), password);
    }

    public bool Verify(string password, string passwordHash)
    {
        var result = _hasher.VerifyHashedPassword(
            new User(),
            passwordHash,
            password
        );

        return result != PasswordVerificationResult.Failed;
    }
}