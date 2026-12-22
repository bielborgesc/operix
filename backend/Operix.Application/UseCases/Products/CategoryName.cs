using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

internal static class CategoryName
{
    public static string Validate(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessException("Nome é obrigatório.");
        return name.Trim();
    }

    // "Acessórios" and "acessorios" would show as two identical filters in the PDV.
    public static async Task EnsureAvailableAsync(
        IProductCategoryRepository categoryRepo, string name, Guid companyId, Guid? categoryId, CancellationToken ct)
    {
        if (await categoryRepo.NameExistsAsync(name, companyId, categoryId, ct))
            throw new BusinessException("Já existe uma categoria com esse nome.");
    }
}
