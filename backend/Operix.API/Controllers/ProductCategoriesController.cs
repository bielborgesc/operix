using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.API.Common;
using Operix.API.Security;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Products;
using Operix.Domain.Enums;

namespace Operix.API.Controllers;

// Every member works with the catalogue (PDV plan, decision 8); only managers delete.
[ApiController]
[Route("api/product-categories")]
[Authorize]
[CompanyAccess]
[ProductModule]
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
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ProductCategoryRequest request, CancellationToken ct)
    {
        var result = await createCategory.ExecuteAsync(companyContext.CompanyId, request, ct);
        return Created($"api/product-categories/{result.Id}", ApiResponse.Ok("Categoria criada com sucesso.", result));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ProductCategoryRequest request, CancellationToken ct)
    {
        var result = await updateCategory.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Ok(ApiResponse.Ok("Categoria atualizada.", result));
    }

    [HttpDelete("{id:guid}")]
    [CompanyAccess(CompanyRole.Owner, CompanyRole.Partner, CompanyRole.Manager)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await deleteCategory.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(ApiResponse.Ok("Categoria removida."));
    }
}
