using System.Security.Claims;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.API.Security;

/// <summary>
/// Exposes the membership validated by <see cref="CompanyAccessAttribute"/>. The raw header is
/// never read here, so an endpoint without the attribute gets an empty company id instead of
/// an unchecked one.
/// </summary>
public class HttpCompanyContext(IHttpContextAccessor accessor) : ICompanyContext
{
    private CompanyMember? Membership =>
        accessor.HttpContext?.Items[CompanyAccessAttribute.MembershipItemKey] as CompanyMember;

    public Guid CompanyId => Membership?.CompanyId ?? Guid.Empty;

    public CompanyRole? Role => Membership?.Role;

    public Guid UserId
    {
        get
        {
            var claim = accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
        }
    }
}
