using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Products;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/product-categories")]
[Authorize]
public class ProductCategoriesController(
    ICompanyContext companyContext,
    GetProductCategoriesUseCase getCategories,
    CreateProductCategoryUseCase createCategory,
    UpdateProductCategoryUseCase updateCategory,
    DeleteProductCategoryUseCase deleteCategory) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await getCategories.ExecuteAsync(companyContext.CompanyId, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ProductCategoryRequest request, CancellationToken ct)
    {
        var result = await createCategory.ExecuteAsync(companyContext.CompanyId, request, ct);
        return Created($"api/product-categories/{result.Id}", new { success = true, message = "Categoria criada com sucesso.", data = result });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ProductCategoryRequest request, CancellationToken ct)
    {
        var result = await updateCategory.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Ok(new { success = true, message = "Categoria atualizada.", data = result });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await deleteCategory.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "Categoria removida." });
    }
}
