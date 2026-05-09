using Operix.Domain.Enums;

namespace Operix.Domain.Entities;

public class Quote
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Number { get; set; } = string.Empty;
    public Guid ClientId { get; set; }
    public Guid ResponsibleId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ClientNotes { get; set; }
    public string? InternalNotes { get; set; }
    public decimal Discount { get; set; }
    public DiscountType DiscountType { get; set; }
    public DateTime ValidUntil { get; set; }
    public QuoteStatus Status { get; set; } = QuoteStatus.Draft;
    public PaymentType PaymentType { get; set; } = PaymentType.Cash;
    public int? InstallmentCount { get; set; }
    public Guid? ServiceOrderId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Company Company { get; set; } = null!;
    public Client Client { get; set; } = null!;
    public User Responsible { get; set; } = null!;
    public ICollection<QuoteItem> Items { get; set; } = [];
}
