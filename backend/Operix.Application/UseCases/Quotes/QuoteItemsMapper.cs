using Operix.Application.DTOs.Quotes;
using Operix.Domain.Entities;

namespace Operix.Application.UseCases.Quotes;

internal static class QuoteItemsMapper
{
    public static IEnumerable<QuoteItem> ToItems(IEnumerable<QuoteItemRequest>? items) =>
        (items ?? []).Select(i => QuoteItem.Create(i.Type, i.Description, i.Quantity, i.UnitPrice));
}
