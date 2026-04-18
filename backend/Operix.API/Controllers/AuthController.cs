using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.Application.DTOs.Auth;
using Operix.Application.UseCases.Auth;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    RegisterUseCase registerUseCase,
    LoginUseCase loginUseCase,
    RefreshTokenUseCase refreshTokenUseCase,
    LogoutUseCase logoutUseCase,
    ForgotPasswordUseCase forgotPasswordUseCase,
    ResetPasswordUseCase resetPasswordUseCase) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var result = await registerUseCase.ExecuteAsync(request, ct);
        SetRefreshTokenCookie(result.RefreshToken);
        return Ok(new { success = true, message = "Cadastro realizado com sucesso.", data = ToSafeResponse(result) });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await loginUseCase.ExecuteAsync(request, ct);
        SetRefreshTokenCookie(result.RefreshToken);
        return Ok(new { success = true, message = "Login realizado com sucesso.", data = ToSafeResponse(result) });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        var token = Request.Cookies["refreshToken"];
        if (string.IsNullOrEmpty(token))
            return Unauthorized(new { success = false, message = "Refresh token não encontrado." });

        var result = await refreshTokenUseCase.ExecuteAsync(token, ct);
        SetRefreshTokenCookie(result.RefreshToken);
        return Ok(new { success = true, message = "Token renovado.", data = ToSafeResponse(result) });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var token = Request.Cookies["refreshToken"];
        if (!string.IsNullOrEmpty(token))
            await logoutUseCase.ExecuteAsync(token, ct);

        Response.Cookies.Delete("refreshToken");
        return Ok(new { success = true, message = "Logout realizado com sucesso." });
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        await forgotPasswordUseCase.ExecuteAsync(request.Email, baseUrl, ct);
        return Ok(new { success = true, message = "Se o e-mail existir, você receberá as instruções em breve." });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        await resetPasswordUseCase.ExecuteAsync(request.Token, request.NewPassword, ct);
        return Ok(new { success = true, message = "Senha redefinida com sucesso." });
    }

    private void SetRefreshTokenCookie(string token)
    {
        Response.Cookies.Append("refreshToken", token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddDays(7)
        });
    }

    private static object ToSafeResponse(AuthResponse r) =>
        new { r.AccessToken, r.UserId, r.UserName, r.UserEmail };
}
