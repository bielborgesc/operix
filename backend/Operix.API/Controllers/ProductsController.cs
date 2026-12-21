using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.API.Common;
using Operix.API.Security;
using Operix.Application.Common;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Products;
using Operix.Domain.Enums;

namespace Operix.API.Controllers;

// Every member registers products and adjusts stock (PDV plan, decision 8 and P1); only managers delete.
// Technicians do not receive or change the cost price (decision D3 of 2026-12-21).
[ApiController]
[Route("api/products")]
[Authorize]
[CompanyAccess]
[ProductModule]
public class ProductsController(
    ICompanyContext companyContext,
    GetProductsUseCase getProducts,
    CreateProductUseCase createProduct,
    GetProductByIdUseCase getProductById,
    UpdateProductUseCase updateProduct,
    DeleteProductUseCase deleteProduct,
    CreateVariantUseCase createVariant,
    UpdateVariantUseCase updateVariant,
    DeleteVariantUseCase deleteVariant,
    AdjustStockUseCase adjustStock,
    GetStockMovementsUseCase getStockMovements) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] Guid? categoryId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await getProducts.ExecuteAsync(CompanyRequester.From(companyContext), search, categoryId, page, pageSize, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest request, CancellationToken ct)
    {
        var result = await createProduct.ExecuteAsync(CompanyRequester.From(companyContext), request, ct);
        return Created($"api/products/{result.Id}", ApiResponse.Ok("Produto criado com sucesso.", result));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await getProductById.ExecuteAsync(CompanyRequester.From(companyContext), id, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductRequest request, CancellationToken ct)
    {
        var result = await updateProduct.ExecuteAsync(CompanyRequester.From(companyContext), id, request, ct);
        return Ok(ApiResponse.Ok("Produto atualizado.", result));
    }

    [HttpDelete("{id:guid}")]
    [CompanyAccess(CompanyRole.Owner, CompanyRole.Partner, CompanyRole.Manager)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await deleteProduct.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(ApiResponse.Ok("Produto removido."));
    }

    [HttpPost("{id:guid}/variants")]
    public async Task<IActionResult> CreateVariant(Guid id, [FromBody] CreateVariantRequest request, CancellationToken ct)
    {
        var result = await createVariant.ExecuteAsync(CompanyRequester.From(companyContext), id, request, ct);
        return Created($"api/products/{id}", ApiResponse.Ok("Variante criada com sucesso.", result));
    }

    [HttpPut("{id:guid}/variants/{variantId:guid}")]
    public async Task<IActionResult> UpdateVariant(
        Guid id, Guid variantId, [FromBody] UpdateVariantRequest request, CancellationToken ct)
    {
        var result = await updateVariant.ExecuteAsync(CompanyRequester.From(companyContext), id, variantId, request, ct);
        return Ok(ApiResponse.Ok("Variante atualizada.", result));
    }

    [HttpDelete("{id:guid}/variants/{variantId:guid}")]
    [CompanyAccess(CompanyRole.Owner, CompanyRole.Partner, CompanyRole.Manager)]
    public async Task<IActionResult> DeleteVariant(Guid id, Guid variantId, CancellationToken ct)
    {
        var result = await deleteVariant.ExecuteAsync(CompanyRequester.From(companyContext), id, variantId, ct);
        return Ok(ApiResponse.Ok("Variante removida.", result));
    }

    [HttpPost("{id:guid}/variants/{variantId:guid}/stock-adjust")]
    public async Task<IActionResult> AdjustStock(
        Guid id, Guid variantId, [FromBody] StockAdjustRequest request, CancellationToken ct)
    {
        var result = await adjustStock.ExecuteAsync(CompanyRequester.From(companyContext), id, variantId, request, ct);
        return Ok(ApiResponse.Ok("Estoque ajustado com sucesso.", result));
    }

    [HttpGet("{id:guid}/stock-movements")]
    public async Task<IActionResult> GetStockMovements(Guid id, [FromQuery] Guid variantId, CancellationToken ct)
    {
        var result = await getStockMovements.ExecuteAsync(companyContext.CompanyId, id, variantId, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }
}
