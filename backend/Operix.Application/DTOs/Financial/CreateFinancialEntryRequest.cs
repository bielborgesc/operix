using System.ComponentModel.DataAnnotations;
using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Financial;

public record CreateFinancialEntryRequest(
    [EnumDataType(typeof(FinancialEntryType))] FinancialEntryType Type,
    [Required, StringLength(FieldLimits.Name)] string Description,
    Guid? ClientId,
    [StringLength(FieldLimits.Name)] string? SupplierName,
    [Range(FieldLimits.MinMoney, FieldLimits.MaxMoney)] decimal Amount,
    DateTime DueDate,
    [Required, StringLength(FieldLimits.ShortText)] string Category,
    [StringLength(FieldLimits.Notes)] string? Notes
);
