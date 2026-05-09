using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Financial;

public record FinancialEntryResponse(
    Guid Id,
    FinancialEntryType Type,
    string Description,
    Guid? ClientId,
    string? ClientName,
    string? SupplierName,
    decimal Amount,
    DateTime DueDate,
    DateTime? PaidAt,
    string Category,
    string? Notes,
    FinancialEntryStatus Status,
    FinancialEntryOrigin Origin,
    Guid? ServiceOrderId,
    Guid? QuoteId,
    decimal? PaidAmount,
    Guid? ParentEntryId,
    int? InstallmentNumber,
    int? TotalInstallments,
    DateTime CreatedAt
);
