using Operix.Application.DTOs.Auth;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Auth;

public class RefreshTokenUseCase(
    IRefreshTokenRepository refreshTokenRepo,
    IUserRepository userRepo,
    IJwtService jwtService)
{
    public async Task<AuthResponse> ExecuteAsync(string rawToken, CancellationToken ct = default)
    {
        var token = await refreshTokenRepo.GetByTokenAsync(rawToken, ct);

        if (token == null || !token.IsActive)
            throw new BusinessException("Refresh token inválido ou expirado.");

        var user = await userRepo.GetByIdAsync(token.UserId, ct);
        if (user == null)
            throw new NotFoundException("Usuário não encontrado.");

        token.RevokedAt = DateTime.UtcNow;
        await refreshTokenRepo.UpdateAsync(token, ct);

        var accessToken = jwtService.GenerateAccessToken(user);
        var rawRefresh = jwtService.GenerateRefreshToken();

        await refreshTokenRepo.AddAsync(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Token = rawRefresh,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow
        }, ct);

        return new AuthResponse(accessToken, rawRefresh, user.Id, user.Name, user.Email);
    }
}
