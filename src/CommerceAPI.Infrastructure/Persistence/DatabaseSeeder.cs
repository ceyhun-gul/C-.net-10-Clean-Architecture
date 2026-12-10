using CommerceAPI.Application.Interfaces;
using CommerceAPI.Application.Interfaces.Repositories;
using CommerceAPI.Application.Interfaces.Security;
using CommerceAPI.Domain.Constants;
using CommerceAPI.Domain.Entities;
using CommerceAPI.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace CommerceAPI.Infrastructure.Persistence;

public class DatabaseSeeder
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly AdminSettings _adminSettings;

    public DatabaseSeeder(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IOptions<AdminSettings> adminSettings)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _adminSettings = adminSettings.Value;
    }

    public async Task SeedAdminAsync()
    {
        if (string.IsNullOrWhiteSpace(_adminSettings.Email) ||
            string.IsNullOrWhiteSpace(_adminSettings.Password))
        {
            return;
        }

        if (_adminSettings.Password.Length < 12)
        {
            throw new InvalidOperationException(
                "Admin şifresi en az 12 karakter olmalıdır.");
        }

        var email = _adminSettings.Email
            .Trim()
            .ToLowerInvariant();

        var existingUser =
            await _userRepository.GetByEmailAsync(email);

        if (existingUser is not null)
        {
            if (existingUser.Role != Roles.Admin)
            {
                throw new InvalidOperationException(
                    "Admin email adresi başka bir kullanıcıya ait.");
            }

            return;
        }

        var admin = new User
        {
            FirstName = _adminSettings.FirstName,
            LastName = _adminSettings.LastName,
            Email = email,
            PasswordHash = _passwordHasher.Hash(
                _adminSettings.Password),
            Role = Roles.Admin,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(admin);

        await _unitOfWork.SaveChangesAsync();
    }
}