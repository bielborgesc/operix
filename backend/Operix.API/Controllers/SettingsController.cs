using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.API.Common;
using Operix.API.Security;
using Operix.Application.DTOs.Settings;
using Operix.Application.UseCases.Settings;
using Operix.Domain.Enums;

namespace Operix.API.Controllers;

// The company comes from the route id, the same value the use cases receive.
[ApiController]
[Route("api/companies/{id:guid}/settings")]
[Authorize]
[CompanyAccess(RouteKey = "id")]
public class SettingsController(
    GetCompanySettingsUseCase getSettings,
    UpdateCompanySettingsUseCase updateSettings) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var result = await getSettings.ExecuteAsync(id, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPut]
    [CompanyAccess(CompanyRole.Owner, CompanyRole.Partner, RouteKey = "id")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCompanySettingsRequest request, CancellationToken ct)
    {
        var result = await updateSettings.ExecuteAsync(id, request, ct);
        return Ok(ApiResponse.Ok("Configurações atualizadas.", result));
    }
}
