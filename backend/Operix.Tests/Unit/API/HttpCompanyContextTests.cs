using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Moq;
using Operix.API.Security;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Tests.Unit.API;

[TestFixture]
public class HttpCompanyContextTests
{
    private static HttpCompanyContext ContextFor(HttpContext? http)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns(http);
        return new HttpCompanyContext(accessor.Object);
    }

    [Test]
    public void CompanyId_HeaderWithoutValidatedMembership_IsEmpty()
    {
        var http = new DefaultHttpContext();
        http.Request.Headers[CompanyAccessAttribute.CompanyHeader] = Guid.NewGuid().ToString();

        var sut = ContextFor(http);

        Assert.That(sut.CompanyId, Is.EqualTo(Guid.Empty));
        Assert.That(sut.Role, Is.Null);
    }

    [Test]
    public void CompanyIdAndRole_ComeFromValidatedMembership()
    {
        var membership = new CompanyMember { CompanyId = Guid.NewGuid(), Role = CompanyRole.Manager, Status = MemberStatus.Active };
        var http = new DefaultHttpContext();
        http.Items[CompanyAccessAttribute.MembershipItemKey] = membership;

        var sut = ContextFor(http);

        Assert.That(sut.CompanyId, Is.EqualTo(membership.CompanyId));
        Assert.That(sut.Role, Is.EqualTo(CompanyRole.Manager));
    }

    [Test]
    public void UserId_ValidClaim_ReturnsGuid()
    {
        var userId = Guid.NewGuid();
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())]))
        };

        Assert.That(ContextFor(http).UserId, Is.EqualTo(userId));
    }

    [Test]
    public void UserId_NoHttpContext_IsEmpty()
    {
        Assert.That(ContextFor(null).UserId, Is.EqualTo(Guid.Empty));
    }
}
