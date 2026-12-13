using CommerceAPI.Api.DTOs;
using CommerceAPI.Application.Exceptions;

namespace CommerceAPI.Api.Middlewares;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)

    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)

    {
        try

        {
            await _next(context);
        }

        catch (Exception ex)

        {
            _logger.LogError(ex, "Beklenmeyen bir hata oluştu.");
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            var statusCode = ex switch

            {
                ArgumentException =>
                    StatusCodes.Status400BadRequest,

                UnauthorizedAccessException =>
                    StatusCodes.Status401Unauthorized,

                KeyNotFoundException =>
                    StatusCodes.Status404NotFound,

                ConflictException =>
                    StatusCodes.Status409Conflict,

                ForbiddenException => StatusCodes.Status403Forbidden,

                _ => StatusCodes.Status500InternalServerError
            };

            context.Response.StatusCode = statusCode;

            context.Response.ContentType = "application/json";

            var response = new ApiResponse<object>

            {
                Success = false,

                Message = "Beklenmeyen bir hata oluştu.",

                Data = null,

                Errors = null,

                TraceId = context.TraceIdentifier
            };

            await context.Response.WriteAsJsonAsync(response);
        }
    }
}