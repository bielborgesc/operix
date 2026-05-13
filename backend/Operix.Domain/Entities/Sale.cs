using Operix.Domain.Enums;

namespace Operix.Domain.Entities;

public class Sale
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Number { get; set; } = string.Empty; // e.g. "VD-0001"
    public Guid? ClientId { get; set; }
    public Guid CashRegisterSessionId { get; set; }
    public Guid SoldByUserId { get; set; }
    public decimal GrossAmount { get; set; }     // sum of subtotals before discount
    public decimal DiscountAmount { get; set; } = 0;
    public decimal TotalAmount { get; set; }     // GrossAmount - DiscountAmount
    public SaleStatus Status { get; set; } = SaleStatus.Completed;
    public DateTime? ClosedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public Company Company { get; set; } = null!;
    public Client? Client { get; set; }
    public CashRegisterSession CashRegisterSession { get; set; } = null!;
    public User SoldByUser { get; set; } = null!;
    public ICollection<SaleItem> Items { get; set; } = [];
    public ICollection<SalePayment> Payments { get; set; } = [];
}
