using Operix.Application.Common;
using Operix.Application.DTOs.Products;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Products;

internal static class VariantAttributes
{
    /// <summary>Turns the free-text pairs of the form into attribute value ids, creating new ones when needed.</summary>
    public static async Task<List<Guid>> ResolveAsync(
        IProductRepository productRepo, Guid companyId, IEnumerable<VariantAttributeInput>? inputs, CancellationToken ct)
    {
        var pairs = (inputs ?? [])
            .Where(i => !string.IsNullOrWhiteSpace(i.AttributeName) && !string.IsNullOrWhiteSpace(i.Value))
            .ToList();
        EnsureNoRepeatedAttribute(pairs);

        var ids = new List<Guid>();
        foreach (var input in pairs)
        {
            var value = await productRepo.GetOrCreateAttributeValueAsync(
                companyId, input.AttributeName.Trim(), input.Value.Trim(), ct);
            if (!ids.Contains(value.Id))
                ids.Add(value.Id);
        }
        return ids;
    }

    // A variant has one value per attribute: "Cor: Azul" and "cor: Verde" cannot both apply.
    private static void EnsureNoRepeatedAttribute(IEnumerable<VariantAttributeInput> pairs)
    {
        var names = new HashSet<string>();
        foreach (var input in pairs)
        {
            if (!names.Add(TextKey.Of(input.AttributeName)))
                throw new BusinessException($"Atributo repetido na variante: {input.AttributeName.Trim()}.");
        }
    }
}
