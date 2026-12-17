using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Financial;

public record UpdateFinancialEntryRequest(
    [Required, StringLength(FieldLimits.Name)] string Description,
    Guid? ClientId,
    [StringLength(FieldLimits.Name)] string? SupplierName,
    [Range(FieldLimits.MinMoney, FieldLimits.MaxMoney)] decimal Amount,
    DateTime DueDate,
    [Required, StringLength(FieldLimits.ShortText)] string Category,
    [StringLength(FieldLimits.Notes)] string? Notes
);
