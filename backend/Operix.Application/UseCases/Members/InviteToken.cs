using Operix.Application.Helpers;
using Operix.Domain.Entities;

namespace Operix.Application.UseCases.Members;

/// <summary>Gives a pending invite a new token. Storing the new hash invalidates any previous link.</summary>
internal static class InviteToken
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(72);

    /// <returns>The raw token, which must only go into the link and never be stored or logged.</returns>
    public static string Renew(CompanyMember invite, DateTime now)
    {
        var rawToken = SecureToken.Generate();
        invite.InviteTokenHash = SecureToken.Hash(rawToken);
        invite.InviteExpiresAt = now.Add(Lifetime);
        return rawToken;
    }
}
