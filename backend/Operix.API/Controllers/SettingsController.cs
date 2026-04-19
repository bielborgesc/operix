using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.API.Filters;
using Operix.Application.DTOs.Settings;
using Operix.Application.UseCases.Settings;
using Operix.Domain.Enums;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/companies/{id:guid}/settings")]
[Authorize]
public class SettingsController(
    GetCompanySettingsUseCase getSettings,
    UpdateCompanySettingsUseCase updateSettings) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var result = await getSettings.ExecuteAsync(id, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPut]
    [RequireRole(CompanyRole.Owner, CompanyRole.Partner)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCompanySettingsRequest request, CancellationToken ct)
    {
        var result = await updateSettings.ExecuteAsync(id, request, ct);
        return Ok(new { success = true, message = "Configurações atualizadas.", data = result });
    }
}
