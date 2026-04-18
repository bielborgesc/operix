using Operix.Domain.Enums;

namespace Operix.Domain.Entities;

public class ServiceOrderStatusHistory
{
    public Guid Id { get; set; }
    public Guid ServiceOrderId { get; set; }
    public ServiceOrderStatus Status { get; set; }
    public Guid ChangedById { get; set; }
    public DateTime ChangedAt { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = null!;
    public User ChangedBy { get; set; } = null!;
}
