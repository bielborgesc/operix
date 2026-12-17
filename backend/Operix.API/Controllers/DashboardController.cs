using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.API.Common;
using Operix.API.Security;
using Operix.Application.Common;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Dashboard;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
[CompanyAccess]
public class DashboardController(ICompanyContext companyContext, GetDashboardUseCase getDashboard) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int? year, [FromQuery] int? month, CancellationToken ct = default)
    {
        var result = await getDashboard.ExecuteAsync(CompanyRequester.From(companyContext), year, month, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }
}
