using Operix.Application.DTOs.Auth;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Application.UseCases.Auth;

/// <summary>Creates the access token and a new refresh token for a signed-in user.</summary>
public class AuthTokenIssuer(IJwtService jwtService, IRefreshTokenRepository refreshTokenRepo)
{
    public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

    /// <param name="familyId">Pass the family of the rotated token, or null to start a new session.</param>
    public async Task<AuthResponse> IssueAsync(User user, Guid? familyId = null, CancellationToken ct = default)
    {
        var rawRefreshToken = SecureToken.Generate();
        var now = DateTime.UtcNow;

        await refreshTokenRepo.AddAsync(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = SecureToken.Hash(rawRefreshToken),
            FamilyId = familyId ?? Guid.NewGuid(),
            ExpiresAt = now.Add(RefreshTokenLifetime),
            CreatedAt = now
        }, ct);

        return new AuthResponse(jwtService.GenerateAccessToken(user), rawRefreshToken, user.Id, user.Name, user.Email);
    }
}
