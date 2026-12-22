using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.API.Common;
using Operix.API.Security;
using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Financial;
using Operix.Domain.Enums;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/financial")]
[Authorize]
[CompanyAccess(CompanyRole.Owner, CompanyRole.Partner, CompanyRole.Manager)]
public class FinancialController(
    ICompanyContext companyContext,
    GetFinancialEntriesUseCase getEntries,
    GetFinancialTotalsUseCase getTotals,
    CreateFinancialEntryUseCase createEntry,
    GetFinancialEntryUseCase getEntry,
    UpdateFinancialEntryUseCase updateEntry,
    DeleteFinancialEntryUseCase deleteEntry,
    MarkAsPaidUseCase markAsPaid) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] FinancialEntryType? type,
        [FromQuery] FinancialEntryStatus? status,
        [FromQuery] Guid? clientId,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var filter = new FinancialEntryFilter(companyContext.CompanyId, type, status, clientId, startDate, endDate, search);
        var result = await getEntries.ExecuteAsync(filter, page, pageSize, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    /// <summary>Totals for the same filters as the list, summed over every page.</summary>
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        [FromQuery] FinancialEntryType? type,
        [FromQuery] FinancialEntryStatus? status,
        [FromQuery] Guid? clientId,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] string? search,
        CancellationToken ct = default)
    {
        var filter = new FinancialEntryFilter(companyContext.CompanyId, type, status, clientId, startDate, endDate, search);
        var result = await getTotals.ExecuteAsync(filter, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateFinancialEntryRequest request, CancellationToken ct)
    {
        var result = await createEntry.ExecuteAsync(companyContext.CompanyId, request, ct);
        return Created($"api/financial/{result.Id}", ApiResponse.Ok("Lançamento criado.", result));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await getEntry.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateFinancialEntryRequest request, CancellationToken ct)
    {
        var result = await updateEntry.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Ok(ApiResponse.Ok("Lançamento atualizado.", result));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await deleteEntry.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(ApiResponse.Ok("Lançamento removido."));
    }

    [HttpPatch("{id:guid}/pay")]
    public async Task<IActionResult> MarkAsPaid(Guid id, [FromBody] MarkAsPaidRequest? request, CancellationToken ct)
    {
        var result = await markAsPaid.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Ok(ApiResponse.Ok("Marcado como pago.", result));
    }
}
