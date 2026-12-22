using Operix.Domain.Enums;

namespace Operix.Domain.Entities;

public class CompanyMember
{
    public Guid Id { get; set; }

    // Null while the invite is pending for an e-mail that has no account yet.
    public Guid? UserId { get; set; }
    public Guid CompanyId { get; set; }
    public CompanyRole Role { get; set; }
    public MemberStatus Status { get; set; }
    public string? InviteEmail { get; set; }
    public string? InviteTokenHash { get; set; }
    public DateTime? InviteExpiresAt { get; set; }
    public DateTime? JoinedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public User? User { get; set; }
    public Company Company { get; set; } = null!;

    public bool IsActive => Status == MemberStatus.Active;
}
