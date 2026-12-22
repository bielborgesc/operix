using Operix.Application.DTOs.Auth;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Auth;

/// <summary>
/// Rotates the refresh token. A token that was already rotated being used again means it leaked,
/// so the whole session family is revoked and the user must sign in again.
/// </summary>
public class RefreshTokenUseCase(
    IRefreshTokenRepository refreshTokenRepo,
    IUserRepository userRepo,
    AuthTokenIssuer tokenIssuer,
    IUnitOfWork unitOfWork)
{
    public const string InvalidTokenMessage = "Sessão expirada. Faça login novamente.";

    public async Task<AuthResponse> ExecuteAsync(string rawToken, CancellationToken ct = default)
    {
        var token = await refreshTokenRepo.GetByHashAsync(SecureToken.Hash(rawToken), ct)
            ?? throw new UnauthorizedException(InvalidTokenMessage);
        var now = DateTime.UtcNow;

        if (token.RevokedAt is not null)
        {
            await refreshTokenRepo.RevokeFamilyAsync(token.FamilyId, now, ct);
            throw new UnauthorizedException(InvalidTokenMessage);
        }

        if (token.ExpiresAt <= now)
            throw new UnauthorizedException(InvalidTokenMessage);

        var user = await userRepo.GetByIdAsync(token.UserId, ct)
            ?? throw new UnauthorizedException(InvalidTokenMessage);

        var rotated = await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Two concurrent requests with the same token: only the first one wins the revoke.
            if (!await refreshTokenRepo.TryRevokeAsync(token.Id, now, ct))
                return null;
            return await tokenIssuer.IssueAsync(user, token.FamilyId, ct);
        }, ct);

        if (rotated is not null)
            return rotated;

        await refreshTokenRepo.RevokeFamilyAsync(token.FamilyId, now, ct);
        throw new UnauthorizedException(InvalidTokenMessage);
    }
}
