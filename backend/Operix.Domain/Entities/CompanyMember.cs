using Operix.Domain.Enums;

namespace Operix.Domain.Entities;

public class CompanyMember
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid CompanyId { get; set; }
    public CompanyRole Role { get; set; }
    public MemberStatus Status { get; set; }
    public string? InviteToken { get; set; }
    public DateTime? InviteExpiresAt { get; set; }
    public DateTime? JoinedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;
    public Company Company { get; set; } = null!;
}
