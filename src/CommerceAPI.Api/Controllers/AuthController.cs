using System.IdentityModel.Tokens.Jwt;
using CommerceAPI.Api.DTOs;
using CommerceAPI.Application.DTOs.Auth;
using CommerceAPI.Application.Interfaces.Services;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using CommerceAPI.Application.Interfaces.Security;

namespace CommerceAPI.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IValidator<RegisterDto> _registerValidator;
    private readonly IValidator<LoginDto> _loginValidator;
    private readonly ITokenBlacklistService _tokenBlacklistService;

    public AuthController(
        IAuthService authService,
        IValidator<RegisterDto> registerValidator,
        IValidator<LoginDto> loginValidator,
        ITokenBlacklistService tokenBlacklistService)

    {
        _authService = authService;

        _registerValidator = registerValidator;

        _loginValidator = loginValidator;

        _tokenBlacklistService = tokenBlacklistService;
    }


    private async Task RevokeAccessTokenAsync()
    {
        if (User.Identity?.IsAuthenticated != true)
            return;

        var tokenId = User.FindFirstValue(
            JwtRegisteredClaimNames.Jti);

        var expirationClaim = User.FindFirstValue(
            JwtRegisteredClaimNames.Exp);

        if (string.IsNullOrWhiteSpace(tokenId))
            return;

        if (!long.TryParse(expirationClaim, out var expiration))
            return;

        var expiresAt = DateTimeOffset
            .FromUnixTimeSeconds(expiration);

        var remainingTime = expiresAt - DateTimeOffset.UtcNow;

        if (remainingTime <= TimeSpan.Zero)
            return;

        await _tokenBlacklistService.RevokeAsync(
            tokenId,
            remainingTime);
    }


    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var validation = await _registerValidator.ValidateAsync(dto);

        if (!validation.IsValid)
        {
            return BadRequest(new ApiResponse<UserResponseDto>
            {
                Success = false,
                Message = "Validasyon hatası.",
                Errors = validation.Errors
                    .Select(x => x.ErrorMessage)
                    .ToList()
            });
        }

        var result = await _authService.RegisterAsync(dto);

        if (result is null)
        {
            return Conflict(new ApiResponse<UserResponseDto>
            {
                Success = false,
                Message = "Bu email adresi zaten kayıtlı."
            });
        }

        return StatusCode(201, new ApiResponse<UserResponseDto>
        {
            Success = true,
            Message = "Kullanıcı başarıyla oluşturuldu.",
            Data = result
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)

    {
        var validationResult =
            await _loginValidator.ValidateAsync(dto);

        if (!validationResult.IsValid)

        {
            return BadRequest(new ApiResponse<AuthResponseDto>

            {
                Success = false,

                Message = "Validasyon hatası.",

                Errors = validationResult.Errors
                    .Select(x => x.ErrorMessage)
                    .ToList()
            });
        }

        var result = await _authService.LoginAsync(dto);

        if (result is null)

        {
            return Unauthorized(new ApiResponse<AuthResponseDto>

            {
                Success = false,

                Message = "Email veya şifre hatalı."
            });
        }

        SetRefreshTokenCookie(
            result.RefreshToken,
            result.RefreshTokenExpiresAt
        );

        return Ok(new ApiResponse<AuthResponseDto>

        {
            Success = true,

            Message = "Giriş başarılı.",

            Data = result.Response
        });
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()

    {
        return Ok(new

        {
            UserId = User.FindFirstValue("sub"),

            Email = User.FindFirstValue("email"),

            Role = User.FindFirstValue(ClaimTypes.Role)
        });
    }

    private void SetRefreshTokenCookie(
        string refreshToken,
        DateTime expiresAt)

    {
        var cookieOptions = new CookieOptions

        {
            HttpOnly = true,

            Secure = true,

            SameSite = SameSiteMode.Strict,

            Expires = expiresAt,

            Path = "/api/auth",

            IsEssential = true
        };

        Response.Cookies.Append(
            "refreshToken",
            refreshToken,
            cookieOptions
        );
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh()

    {
        var refreshToken = Request.Cookies["refreshToken"];

        if (string.IsNullOrWhiteSpace(refreshToken))

        {
            return Unauthorized(new ApiResponse<AuthResponseDto>

            {
                Success = false,

                Message = "Refresh Token bulunamadı."
            });
        }

        var result = await _authService.RefreshAsync(refreshToken);

        if (result is null)

        {
            return Unauthorized(new ApiResponse<AuthResponseDto>

            {
                Success = false,

                Message = "Refresh Token geçersiz veya süresi dolmuş."
            });
        }

        SetRefreshTokenCookie(
            result.RefreshToken,
            result.RefreshTokenExpiresAt
        );

        return Ok(new ApiResponse<AuthResponseDto>

        {
            Success = true,

            Message = "Token başarıyla yenilendi.",

            Data = result.Response
        });
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()

    {
        var refreshToken = Request.Cookies["refreshToken"];

        if (!string.IsNullOrWhiteSpace(refreshToken))

        {
            await RevokeAccessTokenAsync();
            await _authService.LogoutAsync(refreshToken);
        }

        Response.Cookies.Delete("refreshToken", new CookieOptions

        {
            HttpOnly = true,

            Secure = true,

            SameSite = SameSiteMode.Strict,

            Path = "/api/auth"
        });

        return Ok(new ApiResponse<object>

        {
            Success = true,

            Message = "Çıkış başarılı."
        });
    }
}