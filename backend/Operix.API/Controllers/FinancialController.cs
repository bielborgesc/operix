using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.Application.DTOs.Financial;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Financial;
using Operix.Domain.Enums;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/financial")]
[Authorize]
public class FinancialController(
    ICompanyContext companyContext,
    GetFinancialEntriesUseCase getEntries,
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
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await getEntries.ExecuteAsync(companyContext.CompanyId, type, status, clientId, startDate, endDate, page, pageSize, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateFinancialEntryRequest request, CancellationToken ct)
    {
        var result = await createEntry.ExecuteAsync(companyContext.CompanyId, request, ct);
        return Created($"api/financial/{result.Id}", new { success = true, message = "Lançamento criado.", data = result });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await getEntry.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateFinancialEntryRequest request, CancellationToken ct)
    {
        var result = await updateEntry.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Ok(new { success = true, message = "Lançamento atualizado.", data = result });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await deleteEntry.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "Lançamento removido." });
    }

    [HttpPatch("{id:guid}/pay")]
    public async Task<IActionResult> MarkAsPaid(Guid id, [FromBody] MarkAsPaidRequest? request, CancellationToken ct)
    {
        var result = await markAsPaid.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Ok(new { success = true, message = "Marcado como pago.", data = result });
    }
}
