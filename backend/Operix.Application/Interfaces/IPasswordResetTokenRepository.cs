using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface IPasswordResetTokenRepository
{
    Task<PasswordResetToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);
    Task AddAsync(PasswordResetToken token, CancellationToken ct = default);

    /// <summary>Marks the token as used only if nobody used it before. Returns false otherwise.</summary>
    Task<bool> TryMarkUsedAsync(Guid tokenId, DateTime now, CancellationToken ct = default);

    Task InvalidateAllForUserAsync(Guid userId, DateTime now, CancellationToken ct = default);
}
