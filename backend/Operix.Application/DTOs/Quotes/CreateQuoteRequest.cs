using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Quotes;

public record CreateQuoteRequest(
    Guid ClientId,
    string Description,
    string? ClientNotes,
    string? InternalNotes,
    decimal Discount,
    DiscountType DiscountType,
    DateTime? ValidUntil,
    List<QuoteItemRequest> Items,
    PaymentType PaymentType = PaymentType.Cash,
    int? InstallmentCount = null
);

public record QuoteItemRequest(
    QuoteItemType Type,
    string Description,
    decimal Quantity,
    decimal UnitPrice
);
