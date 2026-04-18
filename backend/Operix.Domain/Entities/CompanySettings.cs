namespace Operix.Domain.Entities;

public class CompanySettings
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public int QuoteDefaultValidityDays { get; set; } = 7;
    public bool QuoteAutoCreateOrder { get; set; } = false;
    public string? QuoteDefaultClientNotes { get; set; }

    public Company Company { get; set; } = null!;
}
