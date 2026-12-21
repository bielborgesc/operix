using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.API.Common;
using Operix.API.Security;
using Operix.Application.Common;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Sales;
using Operix.Domain.Enums;

namespace Operix.API.Controllers;

// Everyone who operates the PDV opens and closes the register; withdrawals, deposits and the report
// are for management, and technicians get no totals (decision D2 of 2026-12-21, replacing P6).
[ApiController]
[Route("api/cash-register")]
[Authorize]
[CompanyAccess]
[ProductModule]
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
        var result = await getCurrentSession.ExecuteAsync(CompanyRequester.From(companyContext), ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPost("open")]
    public async Task<IActionResult> Open([FromBody] OpenCashRegisterRequest request, CancellationToken ct)
    {
        var result = await openCashRegister.ExecuteAsync(CompanyRequester.From(companyContext), request, ct);
        return Created("api/cash-register/current", ApiResponse.Ok("Caixa aberto com sucesso.", result));
    }

    [HttpPost("close")]
    public async Task<IActionResult> Close([FromBody] CloseCashRegisterRequest request, CancellationToken ct)
    {
        var result = await closeCashRegister.ExecuteAsync(CompanyRequester.From(companyContext), request, ct);
        return Ok(ApiResponse.Ok("Caixa fechado com sucesso.", result));
    }

    [HttpPost("{id:guid}/movement")]
    [CompanyAccess(CompanyRole.Owner, CompanyRole.Partner, CompanyRole.Manager)]
    public async Task<IActionResult> RegisterMovement(
        Guid id, [FromBody] CashRegisterMovementRequest request, CancellationToken ct)
    {
        var result = await registerMovement.ExecuteAsync(CompanyRequester.From(companyContext), id, request, ct);
        return Ok(ApiResponse.Ok("Movimentação registrada com sucesso.", result));
    }

    [HttpGet("{id:guid}/report")]
    [CompanyAccess(CompanyRole.Owner, CompanyRole.Partner, CompanyRole.Manager)]
    public async Task<IActionResult> GetReport(Guid id, CancellationToken ct)
    {
        var result = await getReport.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }
}
