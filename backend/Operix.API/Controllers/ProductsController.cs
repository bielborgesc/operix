using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Products;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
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
    // ── Products ──────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] Guid? categoryId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await getProducts.ExecuteAsync(companyContext.CompanyId, search, categoryId, page, pageSize, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest request, CancellationToken ct)
    {
        var result = await createProduct.ExecuteAsync(companyContext.CompanyId, request, ct);
        return Created($"api/products/{result.Id}", new { success = true, message = "Produto criado com sucesso.", data = result });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await getProductById.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductRequest request, CancellationToken ct)
    {
        var result = await updateProduct.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Ok(new { success = true, message = "Produto atualizado.", data = result });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await deleteProduct.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "Produto removido." });
    }

    // ── Variants ──────────────────────────────────────────────────────────────

    [HttpPost("{id:guid}/variants")]
    public async Task<IActionResult> CreateVariant(
        Guid id, [FromBody] CreateVariantRequest request, CancellationToken ct)
    {
        var result = await createVariant.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Created($"api/products/{id}", new { success = true, message = "Variante criada com sucesso.", data = result });
    }

    [HttpPut("{id:guid}/variants/{variantId:guid}")]
    public async Task<IActionResult> UpdateVariant(
        Guid id, Guid variantId, [FromBody] UpdateVariantRequest request, CancellationToken ct)
    {
        var result = await updateVariant.ExecuteAsync(companyContext.CompanyId, id, variantId, request, ct);
        return Ok(new { success = true, message = "Variante atualizada.", data = result });
    }

    [HttpDelete("{id:guid}/variants/{variantId:guid}")]
    public async Task<IActionResult> DeleteVariant(Guid id, Guid variantId, CancellationToken ct)
    {
        var result = await deleteVariant.ExecuteAsync(companyContext.CompanyId, id, variantId, ct);
        return Ok(new { success = true, message = "Variante removida.", data = result });
    }

    // ── Stock ─────────────────────────────────────────────────────────────────

    [HttpPost("{id:guid}/variants/{variantId:guid}/stock-adjust")]
    public async Task<IActionResult> AdjustStock(
        Guid id, Guid variantId, [FromBody] StockAdjustRequest request, CancellationToken ct)
    {
        var result = await adjustStock.ExecuteAsync(
            companyContext.CompanyId, companyContext.UserId, id, variantId, request, ct);
        return Ok(new { success = true, message = "Estoque ajustado com sucesso.", data = result });
    }

    [HttpGet("{id:guid}/stock-movements")]
    public async Task<IActionResult> GetStockMovements(
        Guid id,
        [FromQuery] Guid variantId,
        CancellationToken ct)
    {
        var result = await getStockMovements.ExecuteAsync(companyContext.CompanyId, id, variantId, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }
}
