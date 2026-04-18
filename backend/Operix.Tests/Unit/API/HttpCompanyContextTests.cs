using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Moq;
using Operix.API.Middlewares;

namespace Operix.Tests.Unit.API;

[TestFixture]
public class HttpCompanyContextTests
{
    private static HttpCompanyContext BuildSut(IHttpContextAccessor accessor)
        => new(accessor);

    private static Mock<IHttpContextAccessor> BuildAccessorWithHeader(string? headerValue)
    {
        var context = new DefaultHttpContext();
        if (headerValue != null)
            context.Request.Headers["X-Company-Id"] = headerValue;

        var mock = new Mock<IHttpContextAccessor>();
        mock.Setup(a => a.HttpContext).Returns(context);
        return mock;
    }

    private static Mock<IHttpContextAccessor> BuildAccessorWithClaim(string? claimValue)
    {
        var context = new DefaultHttpContext();
        if (claimValue != null)
        {
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, claimValue)
            });
            context.User = new ClaimsPrincipal(identity);
        }

        var mock = new Mock<IHttpContextAccessor>();
        mock.Setup(a => a.HttpContext).Returns(context);
        return mock;
    }

    // CompanyId

    [Test]
    public void CompanyId_ValidGuidHeader_ReturnsCorrectGuid()
    {
        var expected = Guid.NewGuid();
        var accessor = BuildAccessorWithHeader(expected.ToString());
        var sut = BuildSut(accessor.Object);

        Assert.That(sut.CompanyId, Is.EqualTo(expected));
    }

    [Test]
    public void CompanyId_InvalidGuidHeader_ReturnsGuidEmpty()
    {
        var accessor = BuildAccessorWithHeader("not-a-guid");
        var sut = BuildSut(accessor.Object);

        Assert.That(sut.CompanyId, Is.EqualTo(Guid.Empty));
    }

    [Test]
    public void CompanyId_MissingHeader_ReturnsGuidEmpty()
    {
        var accessor = BuildAccessorWithHeader(null);
        var sut = BuildSut(accessor.Object);

        Assert.That(sut.CompanyId, Is.EqualTo(Guid.Empty));
    }

    [Test]
    public void CompanyId_EmptyStringHeader_ReturnsGuidEmpty()
    {
        var accessor = BuildAccessorWithHeader(string.Empty);
        var sut = BuildSut(accessor.Object);

        Assert.That(sut.CompanyId, Is.EqualTo(Guid.Empty));
    }

    [Test]
    public void CompanyId_NullHttpContext_ReturnsGuidEmpty()
    {
        var mock = new Mock<IHttpContextAccessor>();
        mock.Setup(a => a.HttpContext).Returns((HttpContext?)null);
        var sut = BuildSut(mock.Object);

        Assert.That(sut.CompanyId, Is.EqualTo(Guid.Empty));
    }

    [Test]
    public void CompanyId_WhitespaceHeader_ReturnsGuidEmpty()
    {
        var accessor = BuildAccessorWithHeader("   ");
        var sut = BuildSut(accessor.Object);

        Assert.That(sut.CompanyId, Is.EqualTo(Guid.Empty));
    }

    // UserId

    [Test]
    public void UserId_ValidGuidClaim_ReturnsCorrectGuid()
    {
        var expected = Guid.NewGuid();
        var accessor = BuildAccessorWithClaim(expected.ToString());
        var sut = BuildSut(accessor.Object);

        Assert.That(sut.UserId, Is.EqualTo(expected));
    }

    [Test]
    public void UserId_InvalidGuidClaim_ReturnsGuidEmpty()
    {
        var accessor = BuildAccessorWithClaim("not-a-guid");
        var sut = BuildSut(accessor.Object);

        Assert.That(sut.UserId, Is.EqualTo(Guid.Empty));
    }

    [Test]
    public void UserId_MissingClaim_ReturnsGuidEmpty()
    {
        var accessor = BuildAccessorWithClaim(null);
        var sut = BuildSut(accessor.Object);

        Assert.That(sut.UserId, Is.EqualTo(Guid.Empty));
    }

    [Test]
    public void UserId_NullHttpContext_ReturnsGuidEmpty()
    {
        var mock = new Mock<IHttpContextAccessor>();
        mock.Setup(a => a.HttpContext).Returns((HttpContext?)null);
        var sut = BuildSut(mock.Object);

        Assert.That(sut.UserId, Is.EqualTo(Guid.Empty));
    }

    [Test]
    public void UserId_EmptyGuidStringClaim_ReturnsGuidEmpty()
    {
        var accessor = BuildAccessorWithClaim(string.Empty);
        var sut = BuildSut(accessor.Object);

        Assert.That(sut.UserId, Is.EqualTo(Guid.Empty));
    }
}
