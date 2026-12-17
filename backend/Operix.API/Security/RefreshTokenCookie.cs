using Operix.Application.UseCases.Auth;

namespace Operix.API.Security;

public static class RefreshTokenCookie
{
    private const string Name = "refreshToken";

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Append(HttpResponse response, string token) =>
        response.Cookies.Append(Name, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.Add(AuthTokenIssuer.RefreshTokenLifetime)
        });

    public static void Delete(HttpResponse response) => response.Cookies.Delete(Name);
}
