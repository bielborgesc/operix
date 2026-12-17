using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Operix.Application.Interfaces;

namespace Operix.Tests.Integration;

public class OperixApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    public const string FrontendUrl = "http://localhost:5173";
    private const string TestingEnvironment = "Testing";
    private const string HighRateLimit = "100000";

    public CapturingEmailService Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(TestingEnvironment);
        builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
        // A fresh random secret per run: nothing secret lives in the repository.
        builder.UseSetting("Jwt:Secret", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
        builder.UseSetting("App:FrontendUrl", FrontendUrl);
        builder.UseSetting("RateLimiting:AuthRequestsPerMinute", HighRateLimit);

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ILoggerProvider, TestProgressLoggerProvider>();
            services.AddSingleton(Emails);
            services.AddScoped<IEmailService>(sp => sp.GetRequiredService<CapturingEmailService>());
        });
    }
}
