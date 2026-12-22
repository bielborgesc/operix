using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Operix.API.Common;
using Operix.API.Security;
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
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var result = await registerUseCase.ExecuteAsync(request, ct);
        RefreshTokenCookie.Append(Response, result.RefreshToken);
        return Ok(ApiResponse.Ok("Cadastro realizado com sucesso.", ToSafeResponse(result)));
    }

    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await loginUseCase.ExecuteAsync(request, ct);
        RefreshTokenCookie.Append(Response, result.RefreshToken);
        return Ok(ApiResponse.Ok("Login realizado com sucesso.", ToSafeResponse(result)));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        var token = RefreshTokenCookie.Read(Request);
        if (string.IsNullOrEmpty(token))
            return Unauthorized(ApiResponse.Error(RefreshTokenUseCase.InvalidTokenMessage));

        var result = await refreshTokenUseCase.ExecuteAsync(token, ct);
        RefreshTokenCookie.Append(Response, result.RefreshToken);
        return Ok(ApiResponse.Ok("Token renovado.", ToSafeResponse(result)));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var token = RefreshTokenCookie.Read(Request);
        if (!string.IsNullOrEmpty(token))
            await logoutUseCase.ExecuteAsync(token, ct);

        RefreshTokenCookie.Delete(Response);
        return Ok(ApiResponse.Ok("Logout realizado com sucesso."));
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        await forgotPasswordUseCase.ExecuteAsync(request.Email, ct);
        return Ok(ApiResponse.Ok("Se o e-mail existir, você receberá as instruções em breve."));
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        await resetPasswordUseCase.ExecuteAsync(request.Token, request.NewPassword, ct);
        return Ok(ApiResponse.Ok("Senha redefinida com sucesso."));
    }

    // The refresh token travels only in the HttpOnly cookie, never in the response body.
    private static object ToSafeResponse(AuthResponse r) =>
        new { r.AccessToken, r.UserId, r.UserName, r.UserEmail };
}
