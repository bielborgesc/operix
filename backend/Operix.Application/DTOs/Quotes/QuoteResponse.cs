using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Quotes;

public record QuoteResponse(
    Guid Id,
    string Number,
    Guid ClientId,
    string ClientName,
    Guid ResponsibleId,
    string ResponsibleName,
    string Description,
    string? ClientNotes,
    string? InternalNotes,
    decimal Discount,
    DiscountType DiscountType,
    DateTime ValidUntil,
    QuoteStatus Status,
    List<QuoteItemDto> Items,
    decimal Subtotal,
    decimal Total,
    Guid? ServiceOrderId,
    PaymentType PaymentType,
    int? InstallmentCount,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record QuoteItemDto(
    Guid Id,
    QuoteItemType Type,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal Subtotal
);
