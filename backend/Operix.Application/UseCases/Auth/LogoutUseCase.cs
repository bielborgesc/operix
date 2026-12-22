using Operix.Application.Helpers;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Auth;

public class LogoutUseCase(IRefreshTokenRepository refreshTokenRepo)
{
    public async Task ExecuteAsync(string rawToken, CancellationToken ct = default)
    {
        var token = await refreshTokenRepo.GetByHashAsync(SecureToken.Hash(rawToken), ct);
        if (token is not null)
            await refreshTokenRepo.TryRevokeAsync(token.Id, DateTime.UtcNow, ct);
    }
}
