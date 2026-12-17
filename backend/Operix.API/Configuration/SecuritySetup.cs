using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Operix.API.Common;
using Operix.API.Security;
using Operix.Infrastructure.Services;

namespace Operix.API.Configuration;

public static class SecuritySetup
{
    private const string PlaceholderMarker = "CHANGE_ME";
    private const int DefaultAuthRequestsPerMinute = 10;
    private const int MaxRequestBodyBytes = 1024 * 1024;

    /// <summary>
    /// Validates the JWT secret. Outside Development the API refuses to start without a strong secret;
    /// in Development a random one is generated per run so no secret has to live in the repository.
    /// </summary>
    public static JwtOptions ConfigureJwt(this WebApplicationBuilder builder)
    {
        var section = builder.Configuration.GetSection(JwtOptions.SectionName);
        var options = section.Get<JwtOptions>() ?? new JwtOptions();

        if (string.IsNullOrWhiteSpace(options.Secret) && builder.Environment.IsDevelopment())
        {
            options.Secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(JwtOptions.MinSecretBytes * 2));
            builder.Configuration[$"{JwtOptions.SectionName}:{nameof(JwtOptions.Secret)}"] = options.Secret;
        }

        if (Encoding.UTF8.GetByteCount(options.Secret) < JwtOptions.MinSecretBytes || options.Secret.Contains(PlaceholderMarker))
            throw new InvalidOperationException(
                $"Jwt:Secret must be set to a random value of at least {JwtOptions.MinSecretBytes} bytes (environment variable Jwt__Secret).");
        if (string.IsNullOrWhiteSpace(options.Issuer) || string.IsNullOrWhiteSpace(options.Audience))
            throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience must be configured.");

        builder.Services.Configure<JwtOptions>(section);
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwt => jwt.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = options.Issuer,
                ValidAudience = options.Audience,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Secret))
            });
        builder.Services.AddAuthorization();
        return options;
    }

    public static void ConfigureAppOptions(this WebApplicationBuilder builder)
    {
        builder.Services.AddOptions<AppOptions>()
            .Bind(builder.Configuration.GetSection(AppOptions.SectionName))
            .Validate(o => Uri.TryCreate(o.FrontendUrl, UriKind.Absolute, out var uri)
                           && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp),
                "App:FrontendUrl must be the absolute URL of the frontend (environment variable App__FrontendUrl).")
            .ValidateOnStart();
    }

    public static void ConfigureRequestLimits(this WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = MaxRequestBodyBytes);

        var permitPerMinute = builder.Configuration.GetValue("RateLimiting:AuthRequestsPerMinute", DefaultAuthRequestsPerMinute);
        builder.Services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = (context, ct) => new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(
                ApiResponse.Error("Muitas tentativas. Aguarde um minuto e tente novamente."), ct));
            limiter.AddPolicy(RateLimitPolicies.Auth, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = permitPerMinute, Window = TimeSpan.FromMinutes(1) }));
        });
    }

    /// <summary>Model validation errors use the same { success, message, data } body as every other error.</summary>
    public static IMvcBuilder UseApiResponseForValidationErrors(this IMvcBuilder mvc) =>
        mvc.ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .SelectMany(entry => entry.Value!.Errors.Select(error =>
                    string.IsNullOrEmpty(entry.Key) ? error.ErrorMessage : $"{entry.Key}: {error.ErrorMessage}"))
                .ToList();
            return new BadRequestObjectResult(ApiResponse.Error("Dados inválidos.", errors));
        });
}
