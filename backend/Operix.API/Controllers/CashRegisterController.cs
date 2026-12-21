using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Sales;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/cash-register")]
[Authorize]
public class CashRegisterController(
    ICompanyContext companyContext,
    GetCurrentSessionUseCase getCurrentSession,
    OpenCashRegisterUseCase openCashRegister,
    CloseCashRegisterUseCase closeCashRegister,
    RegisterCashMovementUseCase registerMovement,
    GetCashRegisterReportUseCase getReport) : ControllerBase
{
    [HttpGet("current")]
    public async Task<IActionResult> GetCurrent(CancellationToken ct)
    {
        var result = await getCurrentSession.ExecuteAsync(companyContext.CompanyId, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPost("open")]
    public async Task<IActionResult> Open([FromBody] OpenCashRegisterRequest request, CancellationToken ct)
    {
        var result = await openCashRegister.ExecuteAsync(
            companyContext.CompanyId, companyContext.UserId, request, ct);
        return Created($"api/cash-register/current",
            new { success = true, message = "Caixa aberto com sucesso.", data = result });
    }

    [HttpPost("close")]
    public async Task<IActionResult> Close([FromBody] CloseCashRegisterRequest request, CancellationToken ct)
    {
        var result = await closeCashRegister.ExecuteAsync(
            companyContext.CompanyId, companyContext.UserId, request, ct);
        return Ok(new { success = true, message = "Caixa fechado com sucesso.", data = result });
    }

    [HttpPost("{id:guid}/movement")]
    public async Task<IActionResult> RegisterMovement(
        Guid id, [FromBody] CashRegisterMovementRequest request, CancellationToken ct)
    {
        var result = await registerMovement.ExecuteAsync(
            companyContext.CompanyId, companyContext.UserId, id, request, ct);
        return Ok(new { success = true, message = "Movimentação registrada com sucesso.", data = result });
    }

    [HttpGet("{id:guid}/report")]
    public async Task<IActionResult> GetReport(Guid id, CancellationToken ct)
    {
        var result = await getReport.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }
}
