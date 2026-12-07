using CommerceAPI.Api.DTOs;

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