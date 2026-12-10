using CommerceAPI.Application.DTOs.Auth;
using CommerceAPI.Application.Interfaces;
using CommerceAPI.Application.Interfaces.Repositories;
using CommerceAPI.Application.Interfaces.Security;
using CommerceAPI.Application.Interfaces.Services;
using CommerceAPI.Domain.Constants;
using CommerceAPI.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace CommerceAPI.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<AuthService> _logger;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;

    private readonly IRefreshTokenService _refreshTokenService;

    public AuthService(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ILogger<AuthService> logger,
        IJwtTokenService jwtTokenService,
        IRefreshTokenRepository refreshTokenRepository,
        IRefreshTokenService refreshTokenService)

    {
        _userRepository = userRepository;

        _unitOfWork = unitOfWork;

        _passwordHasher = passwordHasher;

        _logger = logger;

        _jwtTokenService = jwtTokenService;

        _refreshTokenRepository = refreshTokenRepository;

        _refreshTokenService = refreshTokenService;
    }

    public async Task<UserResponseDto?> RegisterAsync(RegisterDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        var exists = await _userRepository.ExistsByEmailAsync(email);

        if (exists)
        {
            return null;
        }

        var user = new User
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = email,
            PasswordHash = _passwordHasher.Hash(dto.Password),
            Role = Roles.Customer,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user);

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation(
            "New user registered. UserId: {UserId}",
            user.Id
        );

        return MapToUserResponse(user);
    }

    public async Task<LoginResult?> LoginAsync(LoginDto dto)

    {
        var email = dto.Email.Trim().ToLowerInvariant();

        var user = await _userRepository.GetByEmailAsync(email);

        if (user is null || !user.IsActive)

        {
            return null;
        }

        if (!_passwordHasher.Verify(dto.Password, user.PasswordHash))

        {
            return null;
        }

        // Access Token oluştur

        var (accessToken, expiresAt) =
            _jwtTokenService.GenerateAccessToken(user);

        // Refresh Token oluştur

        var refreshToken = _refreshTokenService.GenerateToken();

        var refreshTokenExpiresAt =
            _refreshTokenService.GetExpirationDate();

        // Refresh Token'ın hashlenmiş halini hazırla

        var refreshTokenEntity = new RefreshToken

        {
            UserId = user.Id,

            TokenHash = _refreshTokenService.HashToken(refreshToken),

            CreatedAt = DateTime.UtcNow,

            ExpiresAt = refreshTokenExpiresAt
        };

        // Veritabanına kaydet

        await _refreshTokenRepository.AddAsync(refreshTokenEntity);

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation(
            "User logged in successfully. UserId: {UserId}",
            user.Id
        );

        return new LoginResult

        {
            Response = new AuthResponseDto

            {
                AccessToken = accessToken,

                ExpiresAt = expiresAt,

                TokenType = "Bearer",

                User = MapToUserResponse(user)
            },

            RefreshToken = refreshToken,

            RefreshTokenExpiresAt = refreshTokenExpiresAt
        };
    }

    private static UserResponseDto MapToUserResponse(User user)

    {
        return new UserResponseDto

        {
            Id = user.Id,

            FirstName = user.FirstName,

            LastName = user.LastName,

            Email = user.Email,

            Role = user.Role,

            IsActive = user.IsActive,

            CreatedAt = user.CreatedAt
        };
    }

    public async Task<LoginResult?> RefreshAsync(string refreshToken)

    {
        if (string.IsNullOrWhiteSpace(refreshToken))

            return null;

        var tokenHash = _refreshTokenService.HashToken(refreshToken);

        var existingToken =
            await _refreshTokenRepository.GetByTokenHashAsync(tokenHash);

        if (existingToken is null ||
            !existingToken.IsActive ||
            !existingToken.User.IsActive)

        {
            return null;
        }

        await _unitOfWork.BeginTransactionAsync();

        try

        {
            // Eski tokenı iptal et

            var revoked = await _refreshTokenRepository
                .RevokeAsync(existingToken.Id);

            if (!revoked)

            {
                await _unitOfWork.RollbackTransactionAsync();

                return null;
            }

            // Yeni Access Token oluştur

            var (accessToken, expiresAt) =
                _jwtTokenService.GenerateAccessToken(existingToken.User);

            // Yeni Refresh Token oluştur

            var newRefreshToken =
                _refreshTokenService.GenerateToken();

            var refreshTokenExpiresAt =
                _refreshTokenService.GetExpirationDate();

            var refreshTokenEntity = new RefreshToken

            {
                UserId = existingToken.UserId,

                TokenHash = _refreshTokenService.HashToken(newRefreshToken),

                CreatedAt = DateTime.UtcNow,

                ExpiresAt = refreshTokenExpiresAt
            };

            await _refreshTokenRepository.AddAsync(refreshTokenEntity);

            await _unitOfWork.SaveChangesAsync();

            await _unitOfWork.CommitTransactionAsync();

            _logger.LogInformation(
                "Token refreshed successfully. UserId: {UserId}",
                existingToken.UserId
            );

            return new LoginResult

            {
                Response = new AuthResponseDto

                {
                    AccessToken = accessToken,

                    ExpiresAt = expiresAt,

                    TokenType = "Bearer",

                    User = MapToUserResponse(existingToken.User)
                },

                RefreshToken = newRefreshToken,

                RefreshTokenExpiresAt = refreshTokenExpiresAt
            };
        }

        catch

        {
            await _unitOfWork.RollbackTransactionAsync();

            throw;
        }
    }

    public async Task LogoutAsync(string refreshToken)

    {
        if (string.IsNullOrWhiteSpace(refreshToken))

            return;

        var tokenHash = _refreshTokenService.HashToken(refreshToken);

        var existingToken = await _refreshTokenRepository
            .GetByTokenHashAsync(tokenHash);

        if (existingToken is null || !existingToken.IsActive)

            return;

        var revoked = await _refreshTokenRepository
            .RevokeAsync(existingToken.Id);

        if (revoked)

        {
            _logger.LogInformation(
                "User logged out successfully. UserId: {UserId}",
                existingToken.UserId
            );
        }
    }
}