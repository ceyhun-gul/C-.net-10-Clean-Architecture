using System.Diagnostics;
using System.Text;

namespace CommerceAPI.Api.Middlewares;

public class RequestLoggingMiddleware

{
    private readonly RequestDelegate _next;

    private readonly ILogger<RequestLoggingMiddleware> _logger;


    string requestBody = string.Empty;

    public RequestLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestLoggingMiddleware> logger)

    {
        _next = next;

        _logger = logger;
    }


    public async Task InvokeAsync(HttpContext context)

    {
        if (context.Request.Path.StartsWithSegments("/api/auth"))

        {
            await _next(context);

            return;
        }

        var stopwatch = Stopwatch.StartNew();


        var originalBodyStream = context.Response.Body;
        using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;
        try

        {
            if (
                context.Request.ContentType?.Contains("application/json") == true &&
                context.Request.ContentLength is > 0 and <= 32768
            )

            {
                context.Request.EnableBuffering();

                using var reader = new StreamReader(
                    context.Request.Body,
                    Encoding.UTF8,
                    detectEncodingFromByteOrderMarks: false,
                    leaveOpen: true
                );

                requestBody = await reader.ReadToEndAsync();

                context.Request.Body.Position = 0;
            }

            await _next(context);
            responseBody.Position = 0;

            var responseBodyText = await new StreamReader(responseBody).ReadToEndAsync();

            responseBody.Position = 0;

            await responseBody.CopyToAsync(originalBodyStream);

            context.Response.Body = originalBodyStream;

            responseBody.Position = 0;


            _logger.LogInformation(
                "TraceId: {TraceId} | ResponseBody: {ResponseBody}",
                context.TraceIdentifier,
                responseBodyText
            );
        }

        finally

        {
            context.Response.Body = originalBodyStream;
            stopwatch.Stop();


            _logger.LogInformation(
                "TraceId: {TraceId} | HTTP {Method} {Path} responded {StatusCode} in {ElapsedMilliseconds} ms | RequestBody: {RequestBody}",
                context.TraceIdentifier,
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                requestBody
            );
        }
    }
}