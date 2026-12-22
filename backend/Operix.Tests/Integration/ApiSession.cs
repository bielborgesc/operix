using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Operix.Tests.Integration;

/// <summary>
/// One logged-in user talking to the API. It keeps the access token, the refresh cookie
/// (handled by hand because the cookie is Secure) and the selected company header.
/// </summary>
public sealed class ApiSession : IDisposable
{
    private const string CompanyHeader = "X-Company-Id";
    private const string RefreshCookieName = "refreshToken";
    public const string Password = "senhaTeste123";

    public HttpClient Http { get; }
    public string Email { get; }
    public Guid UserId { get; private set; }
    public string? RefreshToken { get; private set; }

    private ApiSession(OperixApiFactory factory, string email)
    {
        Http = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false
        });
        Email = email;
    }

    public static string NewEmail(string prefix = "user") => $"{prefix}-{Guid.NewGuid():N}@example.com";

    public static async Task<ApiSession> RegisterAsync(OperixApiFactory factory, string? email = null)
    {
        var session = new ApiSession(factory, email ?? NewEmail());
        var response = await session.Http.PostAsJsonAsync("/api/auth/register",
            new { name = "Pessoa Teste", email = session.Email, password = Password });
        await session.AcceptAuthResponseAsync(response);
        return session;
    }

    public async Task<Guid> CreateCompanyAsync(string name = "Empresa Teste")
    {
        var data = await DataAsync(await Http.PostAsJsonAsync("/api/companies",
            new { name, segment = "Assistência técnica", phone = "11999990000" }), HttpStatusCode.Created);
        var companyId = data.GetProperty("id").GetGuid();
        UseCompany(companyId);
        return companyId;
    }

    public void UseCompany(Guid companyId)
    {
        Http.DefaultRequestHeaders.Remove(CompanyHeader);
        Http.DefaultRequestHeaders.Add(CompanyHeader, companyId.ToString());
    }

    public void UseRawCompanyHeader(string value)
    {
        Http.DefaultRequestHeaders.Remove(CompanyHeader);
        Http.DefaultRequestHeaders.TryAddWithoutValidation(CompanyHeader, value);
    }

    public void ClearCompany() => Http.DefaultRequestHeaders.Remove(CompanyHeader);

    public async Task<HttpResponseMessage> RefreshAsync(string? refreshToken = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        var token = refreshToken ?? RefreshToken;
        if (token is not null)
            request.Headers.Add("Cookie", $"{RefreshCookieName}={token}");
        return await Http.SendAsync(request);
    }

    public async Task AcceptAuthResponseAsync(HttpResponseMessage response)
    {
        var data = await DataAsync(response);
        UserId = data.GetProperty("userId").GetGuid();
        Http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", data.GetProperty("accessToken").GetString());
        RefreshToken = ReadRefreshCookie(response);
    }

    public async Task<Guid> CreateClientAsync(string name = "Cliente Teste")
    {
        var data = await DataAsync(await Http.PostAsJsonAsync("/api/clients", new { name, type = "Individual" }), HttpStatusCode.Created);
        return data.GetProperty("id").GetGuid();
    }

    public static async Task<JsonElement> DataAsync(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var body = await BodyAsync(response);
        Assert.That(response.StatusCode, Is.EqualTo(expected), body.ToString());
        return body.GetProperty("data");
    }

    public static async Task<JsonElement> BodyAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(string.IsNullOrEmpty(text) ? "{}" : text).RootElement.Clone();
    }

    private static string? ReadRefreshCookie(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var cookies))
            return null;
        var prefix = RefreshCookieName + "=";
        var cookie = cookies.FirstOrDefault(c => c.StartsWith(prefix, StringComparison.Ordinal));
        return cookie?[prefix.Length..].Split(';')[0];
    }

    public void Dispose() => Http.Dispose();
}
