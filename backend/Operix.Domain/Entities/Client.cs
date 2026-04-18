using Operix.Domain.Enums;
using Operix.Domain.ValueObjects;

namespace Operix.Domain.Entities;

public class Client
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public ClientType Type { get; set; }
    public string? Document { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public Address Address { get; set; } = new();
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public Company Company { get; set; } = null!;
    public ICollection<ServiceOrder> ServiceOrders { get; set; } = [];
    public ICollection<FinancialEntry> FinancialEntries { get; set; } = [];
}
