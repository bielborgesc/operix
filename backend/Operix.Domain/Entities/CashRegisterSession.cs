using Operix.Domain.Enums;

namespace Operix.Domain.Entities;

public class CashRegisterSession
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid OpenedByUserId { get; set; }
    public Guid? ClosedByUserId { get; set; }
    public decimal OpeningAmount { get; set; }
    public decimal? ClosingAmount { get; set; }
    public CashRegisterStatus Status { get; set; } = CashRegisterStatus.Open;
    public DateTime OpenedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    public Company Company { get; set; } = null!;
    public User OpenedByUser { get; set; } = null!;
    public User? ClosedByUser { get; set; }
    public ICollection<CashRegisterMovement> Movements { get; set; } = [];
    public ICollection<Sale> Sales { get; set; } = [];
}
