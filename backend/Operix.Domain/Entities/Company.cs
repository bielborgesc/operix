using Operix.Domain.Enums;
using Operix.Domain.ValueObjects;

namespace Operix.Domain.Entities;

public class Company
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? TradeName { get; set; }
    public string? Document { get; set; }
    public string Segment { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? LogoUrl { get; set; }
    public Address Address { get; set; } = new();
    public BusinessType BusinessType { get; set; } = BusinessType.ServiceOnly;
    public DateTime CreatedAt { get; set; }

    // Last numbers handed out; incremented atomically so numbers never repeat.
    public int LastServiceOrderNumber { get; set; }
    public int LastQuoteNumber { get; set; }
    public int LastSaleNumber { get; set; }

    public ICollection<CompanyMember> Members { get; set; } = [];
    public ICollection<Client> Clients { get; set; } = [];
    public ICollection<ServiceOrder> ServiceOrders { get; set; } = [];
    public ICollection<Quote> Quotes { get; set; } = [];
    public ICollection<FinancialEntry> FinancialEntries { get; set; } = [];
    public ICollection<Waitlist> WaitlistEntries { get; set; } = [];
    public CompanySettings Settings { get; set; } = null!;
}
