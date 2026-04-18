using Operix.Domain.Enums;

namespace Operix.Domain.Entities;

public class ServiceOrder
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Number { get; set; } = string.Empty;
    public Guid ClientId { get; set; }
    public Guid? AssignedToId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? InternalNotes { get; set; }
    public DateTime? ExpectedDate { get; set; }
    public DateTime? ClosedAt { get; set; }
    public decimal TotalValue { get; set; }
    public ServiceOrderStatus Status { get; set; } = ServiceOrderStatus.Open;
    public Guid? QuoteId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Company Company { get; set; } = null!;
    public Client Client { get; set; } = null!;
    public User? AssignedTo { get; set; }
    public ICollection<ServiceOrderService> Services { get; set; } = [];
    public ICollection<ServiceOrderPart> Parts { get; set; } = [];
    public ICollection<ServiceOrderStatusHistory> StatusHistory { get; set; } = [];
}
