using Operix.API.Common;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Operix.API.Configuration;
using Operix.API.Middlewares;
using Operix.Infrastructure.Persistence;

// Dates are stored as "timestamp without time zone" holding UTC values (see the migrations).
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection is not configured (user-secrets or environment variable ConnectionStrings__DefaultConnection).");

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
    })
    .UseApiResponseForValidationErrors();
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();

builder.ConfigureJwt();
builder.ConfigureAppOptions();
builder.ConfigureRequestLimits();
builder.ConfigureForwardedHeaders();
builder.RequireAllowedHosts();

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddUseCases();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"])
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
              .WithExposedHeaders("Retry-After");
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// First, so the rate limiter and the logs see the client's IP instead of the proxy's.
app.UseForwardedHeaders();
app.UseMiddleware<SecurityHeadersMiddleware>();
// HTTPS is terminated by the reverse proxy; X-Forwarded-Proto tells HSTS the request was secure.
if (!app.Environment.IsDevelopment())
    app.UseHsts();
app.UseCors();
app.UseMiddleware<ExceptionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapGet("/api/health", () => Results.Ok());
app.MapControllers();

app.Run();

// Lets the integration tests start the API with WebApplicationFactory<Program>.
public partial class Program;
