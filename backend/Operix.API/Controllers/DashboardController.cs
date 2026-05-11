using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Dashboard;
using Operix.Domain.Enums;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController(
    ICompanyContext companyContext,
    ICompanyMemberRepository memberRepo,
    GetDashboardUseCase getDashboard) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken ct = default)
    {
        var member = await memberRepo.GetByUserAndCompanyAsync(companyContext.UserId, companyContext.CompanyId, ct);
        var isTechnician = member?.Role == CompanyRole.Technician;

        var result = await getDashboard.ExecuteAsync(companyContext.CompanyId, companyContext.UserId, isTechnician, year, month, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }
}
