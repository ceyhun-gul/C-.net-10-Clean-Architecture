using CommerceAPI.Application;
using CommerceAPI.Infrastructure;
using CommerceAPI.Api.Middlewares;
using CommerceAPI.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddCustomOpenApi();
// Katman bağımlılıkları
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.AddCustomLogging();
builder.Services.AddCustomAuthentication(builder.Configuration);
var app = builder.Build();


app.UseMiddleware<ExceptionMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/openapi/v1.json",
            "CommerceAPI v1"
        );
    });
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();