using CommerceAPI.Application;
using CommerceAPI.Infrastructure;
using CommerceAPI.Api.Middlewares;
using CommerceAPI.Api.Extensions;
using CommerceAPI.Api.Services;
using CommerceAPI.Application.Interfaces.Security;
using CommerceAPI.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddCustomOpenApi();
// Katman bağımlılıkları
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.AddCustomLogging();
builder.Services.AddCustomAuthentication(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<
    ICurrentUserService, CurrentUserService>();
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

if (app.Environment.IsDevelopment())

{
    await using var scope = app.Services.CreateAsyncScope();

    var seeder = scope.ServiceProvider
        .GetRequiredService<DatabaseSeeder>();

    await seeder.SeedAdminAsync();
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();