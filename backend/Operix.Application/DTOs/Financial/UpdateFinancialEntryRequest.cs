namespace Operix.Application.DTOs.Financial;

public record UpdateFinancialEntryRequest(
    string Description,
    Guid? ClientId,
    string? SupplierName,
    decimal Amount,
    DateTime DueDate,
    string Category,
    string? Notes
);
