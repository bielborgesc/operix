using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPut]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request, CancellationToken ct)
    {
        var result = await updateProfile.ExecuteAsync(companyContext.UserId, request, ct);
        return Ok(new { success = true, message = "Perfil atualizado.", data = result });
    }

    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        await changePassword.ExecuteAsync(companyContext.UserId, request, ct);
        return Ok(new { success = true, message = "Senha alterada com sucesso." });
    }
}
