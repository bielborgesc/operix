namespace Operix.Domain.Entities;

public class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    // Only the SHA-256 hash is stored, so a database leak does not expose usable sessions.
    public string TokenHash { get; set; } = string.Empty;
    // Every rotation keeps the family id; reusing a rotated token revokes the whole family.
    public Guid FamilyId { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;

    public bool IsActive => RevokedAt == null && DateTime.UtcNow < ExpiresAt;
}
