using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Sales;
using Operix.Domain.Enums;
using Operix.Infrastructure.Documents;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/sales")]
[Authorize]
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
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] Guid? sessionId = null,
        CancellationToken ct = default)
    {
        SaleStatus? saleStatus = null;
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<SaleStatus>(status, true, out var parsed))
            saleStatus = parsed;

        var result = await getSales.ExecuteAsync(
            companyContext.CompanyId, page, pageSize, search, saleStatus, sessionId, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSaleRequest request, CancellationToken ct)
    {
        var result = await createSale.ExecuteAsync(
            companyContext.CompanyId, companyContext.UserId, request, ct);
        return Created($"api/sales/{result.Id}",
            new { success = true, message = "Venda realizada com sucesso.", data = result });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await getSaleById.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPatch("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var result = await cancelSale.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "Venda cancelada com sucesso.", data = result });
    }

    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> GetPdf(Guid id, CancellationToken ct)
    {
        var data = await getSalePdf.ExecuteAsync(companyContext.CompanyId, id, ct);
        var pdf = SaleReceiptDocument.Generate(data);
        return File(pdf, "application/pdf", $"recibo-{data.Sale.Number}.pdf");
    }
}
