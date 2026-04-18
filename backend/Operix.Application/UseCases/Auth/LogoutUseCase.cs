using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Auth;

public class LogoutUseCase(IRefreshTokenRepository refreshTokenRepo)
{
    public async Task ExecuteAsync(string rawToken, CancellationToken ct = default)
    {
        var token = await refreshTokenRepo.GetByTokenAsync(rawToken, ct);
        if (token is { IsActive: true })
        {
            token.RevokedAt = DateTime.UtcNow;
            await refreshTokenRepo.UpdateAsync(token, ct);
        }
    }
}
