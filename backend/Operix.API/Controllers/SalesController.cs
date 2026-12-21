using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.API.Common;
using Operix.API.Security;
using Operix.Application.Common;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Sales;
using Operix.Domain.Enums;
using Operix.Infrastructure.Documents;

namespace Operix.API.Controllers;

// Everyone sells (PDV plan, decision 8); technicians only see their own sales; only managers cancel.
[ApiController]
[Route("api/sales")]
[Authorize]
[CompanyAccess]
[ProductModule]
public class SalesController(
    ICompanyContext companyContext,
    GetSalesUseCase getSales,
    CreateSaleUseCase createSale,
    GetSaleByIdUseCase getSaleById,
    CancelSaleUseCase cancelSale,
    GetSalePdfUseCase getSalePdf) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] SaleStatus? status,
        [FromQuery] Guid? sessionId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await getSales.ExecuteAsync(
            CompanyRequester.From(companyContext), page, pageSize, search, status, sessionId, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSaleRequest request, CancellationToken ct)
    {
        var result = await createSale.ExecuteAsync(CompanyRequester.From(companyContext), request, ct);
        if (!result.Created)
            return Ok(ApiResponse.Ok("Venda já registrada.", result.Sale));
        return Created($"api/sales/{result.Sale.Id}", ApiResponse.Ok("Venda realizada com sucesso.", result.Sale));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await getSaleById.ExecuteAsync(CompanyRequester.From(companyContext), id, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPatch("{id:guid}/cancel")]
    [CompanyAccess(CompanyRole.Owner, CompanyRole.Partner, CompanyRole.Manager)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var result = await cancelSale.ExecuteAsync(CompanyRequester.From(companyContext), id, ct);
        return Ok(ApiResponse.Ok("Venda cancelada com sucesso.", result));
    }

    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> GetPdf(Guid id, CancellationToken ct)
    {
        var data = await getSalePdf.ExecuteAsync(CompanyRequester.From(companyContext), id, ct);
        var pdf = SaleReceiptDocument.Generate(data);
        return File(pdf, "application/pdf", $"recibo-{data.Sale.Number}.pdf");
    }
}
