using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);
    Task AddAsync(RefreshToken token, CancellationToken ct = default);

    /// <summary>Revokes the token only if it is still active. Returns false when it was already revoked.</summary>
    Task<bool> TryRevokeAsync(Guid tokenId, DateTime now, CancellationToken ct = default);

    Task RevokeFamilyAsync(Guid familyId, DateTime now, CancellationToken ct = default);
    Task RevokeAllForUserAsync(Guid userId, DateTime now, CancellationToken ct = default);
}
