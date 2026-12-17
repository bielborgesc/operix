using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.API.Common;
using Operix.API.Security;
using Operix.Application.Common;
using Operix.Application.DTOs.Quotes;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Quotes;
using Operix.Domain.Enums;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/quotes")]
[Authorize]
[CompanyAccess(CompanyRole.Owner, CompanyRole.Partner, CompanyRole.Manager)]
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
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateQuoteRequest request, CancellationToken ct)
    {
        var result = await createQuote.ExecuteAsync(CompanyRequester.From(companyContext), request, ct);
        return Created($"api/quotes/{result.Id}", ApiResponse.Ok("Orçamento criado.", result));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await getQuote.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateQuoteRequest request, CancellationToken ct)
    {
        var result = await updateQuote.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Ok(ApiResponse.Ok("Orçamento atualizado.", result));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await deleteQuote.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(ApiResponse.Ok("Orçamento removido."));
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] ChangeQuoteStatusRequest request, CancellationToken ct)
    {
        var result = await changeStatus.ExecuteAsync(CompanyRequester.From(companyContext), id, request, ct);
        return Ok(ApiResponse.Ok("Status atualizado.", result));
    }

    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> GetPdf(Guid id, CancellationToken ct)
    {
        var pdf = await generatePdf.ExecuteAsync(companyContext.CompanyId, id, ct);
        return File(pdf, "application/pdf", $"orcamento-{id}.pdf");
    }
}
