using System.ComponentModel.DataAnnotations;
using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Quotes;

public record UpdateQuoteRequest(
    [Required, StringLength(FieldLimits.Description)] string Description,
    [StringLength(FieldLimits.Notes)] string? ClientNotes,
    [StringLength(FieldLimits.Notes)] string? InternalNotes,
    [Range(FieldLimits.MinMoney, FieldLimits.MaxMoney)] decimal Discount,
    [EnumDataType(typeof(DiscountType))] DiscountType DiscountType,
    DateTime ValidUntil,
    [Required, MaxLength(FieldLimits.MaxItems)] List<QuoteItemRequest> Items,
    [EnumDataType(typeof(PaymentType))] PaymentType PaymentType = PaymentType.Cash,
    int? InstallmentCount = null
);
