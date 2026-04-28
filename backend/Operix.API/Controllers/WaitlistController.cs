using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.Application.DTOs.Waitlist;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Waitlist;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/waitlist")]
[Authorize]
public class WaitlistController(AddToWaitlistUseCase addUseCase, ICompanyContext companyContext) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Add([FromBody] AddToWaitlistRequest request, CancellationToken ct)
    {
        await addUseCase.ExecuteAsync(companyContext.CompanyId, request, ct);
        return Ok(new { success = true, message = "Cadastrado na lista de espera." });
    }
}
