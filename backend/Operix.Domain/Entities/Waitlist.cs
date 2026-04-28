namespace Operix.Domain.Entities;

public class Waitlist
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
