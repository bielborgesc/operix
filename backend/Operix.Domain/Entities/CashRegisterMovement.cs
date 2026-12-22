using Operix.Domain.Enums;

namespace Operix.Domain.Entities;

public class CashRegisterMovement
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public CashRegisterMovementType Type { get; set; }
    public decimal Amount { get; set; } // always positive
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public CashRegisterSession Session { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
}
