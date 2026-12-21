using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Products;

internal static class VariantAttributes
{
    /// <summary>Turns the free-text pairs of the form into attribute value ids, creating new ones when needed.</summary>
    public static async Task<List<Guid>> ResolveAsync(
        IProductRepository productRepo, Guid companyId, IEnumerable<VariantAttributeInput>? inputs, CancellationToken ct)
    {
        var ids = new List<Guid>();
        foreach (var input in inputs ?? [])
        {
            if (string.IsNullOrWhiteSpace(input.AttributeName) || string.IsNullOrWhiteSpace(input.Value))
                continue;

            var value = await productRepo.GetOrCreateAttributeValueAsync(
                companyId, input.AttributeName.Trim(), input.Value.Trim(), ct);
            if (!ids.Contains(value.Id))
                ids.Add(value.Id);
        }
        return ids;
    }
}
