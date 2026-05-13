using Operix.Domain.Enums;

namespace Operix.Domain.Entities;

public class FinancialEntry
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public FinancialEntryType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid? ClientId { get; set; }
    public string? SupplierName { get; set; }
    public decimal Amount { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? PaidAt { get; set; }
    public string Category { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public FinancialEntryStatus Status { get; set; } = FinancialEntryStatus.Open;
    public FinancialEntryOrigin Origin { get; set; } = FinancialEntryOrigin.Manual;
    public decimal? PaidAmount { get; set; }
    public Guid? ParentEntryId { get; set; }
    public int? InstallmentNumber { get; set; }
    public int? TotalInstallments { get; set; }
    public Guid? ServiceOrderId { get; set; }
    public Guid? QuoteId { get; set; }
    public Guid? SaleId { get; set; }
    public DateTime CreatedAt { get; set; }

    public Company Company { get; set; } = null!;
    public Client? Client { get; set; }
}
