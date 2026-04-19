using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.Application.DTOs.Quotes;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Quotes;
using Operix.Domain.Enums;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/quotes")]
[Authorize]
public class QuotesController(
    ICompanyContext companyContext,
    GetQuotesUseCase getQuotes,
    CreateQuoteUseCase createQuote,
    GetQuoteUseCase getQuote,
    UpdateQuoteUseCase updateQuote,
    DeleteQuoteUseCase deleteQuote,
    ChangeQuoteStatusUseCase changeStatus,
    GenerateQuotePdfUseCase generatePdf) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] QuoteStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await getQuotes.ExecuteAsync(companyContext.CompanyId, search, status, page, pageSize, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateQuoteRequest request, CancellationToken ct)
    {
        var result = await createQuote.ExecuteAsync(companyContext.CompanyId, companyContext.UserId, request, ct);
        return Created($"api/quotes/{result.Id}", new { success = true, message = "Orçamento criado.", data = result });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await getQuote.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateQuoteRequest request, CancellationToken ct)
    {
        var result = await updateQuote.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Ok(new { success = true, message = "Orçamento atualizado.", data = result });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await deleteQuote.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "Orçamento removido." });
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] ChangeQuoteStatusRequest request, CancellationToken ct)
    {
        var result = await changeStatus.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Ok(new { success = true, message = "Status atualizado.", data = result });
    }

    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> GetPdf(Guid id, CancellationToken ct)
    {
        var pdf = await generatePdf.ExecuteAsync(companyContext.CompanyId, id, ct);
        return File(pdf, "application/pdf", $"orcamento-{id}.pdf");
    }
}
