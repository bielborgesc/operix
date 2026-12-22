using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.API.Common;
using Operix.API.Security;
using Operix.Application.DTOs.Users;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Users;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/users/me")]
[Authorize]
public class UsersController(
    ICompanyContext companyContext,
    GetProfileUseCase getProfile,
    UpdateProfileUseCase updateProfile,
    ChangePasswordUseCase changePassword) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetProfile(CancellationToken ct)
    {
        var result = await getProfile.ExecuteAsync(companyContext.UserId, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPut]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request, CancellationToken ct)
    {
        var result = await updateProfile.ExecuteAsync(companyContext.UserId, request, ct);
        return Ok(ApiResponse.Ok("Perfil atualizado.", result));
    }

    /// <summary>Ends every other session and renews the refresh cookie of the current one.</summary>
    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        var tokens = await changePassword.ExecuteAsync(companyContext.UserId, request, ct);
        RefreshTokenCookie.Append(Response, tokens.RefreshToken);
        return Ok(ApiResponse.Ok("Senha alterada com sucesso."));
    }
}
