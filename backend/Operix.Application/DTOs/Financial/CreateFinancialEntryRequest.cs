using Operix.Domain.Enums;

namespace Operix.Application.DTOs.Financial;

public record CreateFinancialEntryRequest(
    FinancialEntryType Type,
    string Description,
    Guid? ClientId,
    string? SupplierName,
    decimal Amount,
    DateTime DueDate,
    string Category,
    string? Notes
);
