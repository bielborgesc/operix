using Microsoft.AspNetCore.Hosting;
using System.Net;

namespace Operix.Tests.Integration;

/// <summary>Headers that tell the browser how to treat every API response.</summary>
[TestFixture]
public class SecurityHeadersTests : IntegrationTestBase
{
    private const string PublicHost = "api.example.test";

    [TestCase("/api/health", HttpStatusCode.OK)]
    [TestCase("/api/products", HttpStatusCode.Unauthorized)]
    [TestCase("/api/does-not-exist", HttpStatusCode.NotFound)]
    public async Task EveryResponse_CarriesTheSecurityHeaders(string path, HttpStatusCode expected)
    {
        using var client = Factory.CreateClient();

        var response = await client.GetAsync(path);

        Assert.That(response.StatusCode, Is.EqualTo(expected));
        Assert.That(Header(response, "X-Content-Type-Options"), Is.EqualTo("nosniff"));
        Assert.That(Header(response, "Referrer-Policy"), Is.EqualTo("no-referrer"));
        Assert.That(Header(response, "X-Frame-Options"), Is.EqualTo("DENY"));
        Assert.That(Header(response, "Content-Security-Policy"), Is.EqualTo("default-src 'none'; frame-ancestors 'none'"));
        Assert.That(Header(response, "Permissions-Policy"), Does.Contain("camera=()"));
    }

    [Test]
    public async Task OutsideDevelopment_HttpsResponsesCarryHsts()
    {
        // HSTS is never sent for localhost, so this uses a public-looking (reserved) host name.
        using var factory = Factory.WithWebHostBuilder(b => b.UseSetting("AllowedHosts", PublicHost));
        using var client = factory.CreateClient(new() { BaseAddress = new Uri($"https://{PublicHost}") });

        var response = await client.GetAsync("/api/health");

        Assert.That(Header(response, "Strict-Transport-Security"), Does.StartWith("max-age="));
    }

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : null;
}
