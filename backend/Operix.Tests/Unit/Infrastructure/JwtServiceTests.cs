using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Operix.Domain.Entities;
using Operix.Infrastructure.Services;

namespace Operix.Tests.Unit.Infrastructure;

[TestFixture]
public class JwtServiceTests
{
    private JwtService _sut = null!;

    private static readonly string ValidSecret = new string('A', 64);
    private const string ValidIssuer = "operix-issuer";
    private const string ValidAudience = "operix-audience";

    [SetUp]
    public void SetUp()
    {
        _sut = new JwtService(Options.Create(new JwtOptions
        {
            Secret = ValidSecret,
            Issuer = ValidIssuer,
            Audience = ValidAudience
        }));
    }

    private static User BuildUser() => new()
    {
        Id = Guid.NewGuid(),
        Name = "John Doe",
        Email = "john@example.com",
        PasswordHash = "hash"
    };

    // GenerateAccessToken

    [Test]
    public void GenerateAccessToken_ValidUser_ReturnsNonEmptyString()
    {
        var user = BuildUser();

        var token = _sut.GenerateAccessToken(user);

        Assert.That(token, Is.Not.Null.And.Not.Empty);
    }

    [Test]
    public void GenerateAccessToken_ValidUser_ReturnsValidJwtFormat()
    {
        var user = BuildUser();

        var token = _sut.GenerateAccessToken(user);
        var parts = token.Split('.');

        Assert.That(parts.Length, Is.EqualTo(3));
    }

    [Test]
    public void GenerateAccessToken_ValidUser_ContainsNameIdentifierClaim()
    {
        var user = BuildUser();

        var token = _sut.GenerateAccessToken(user);
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        var claim = parsed.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier
                                                    || c.Type == "nameid"
                                                    || c.Type == "sub");

        Assert.That(claim?.Value, Is.EqualTo(user.Id.ToString()));
    }

    [Test]
    public void GenerateAccessToken_ValidUser_ContainsEmailClaim()
    {
        var user = BuildUser();

        var token = _sut.GenerateAccessToken(user);
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        var claim = parsed.Claims.FirstOrDefault(c =>
            c.Type == ClaimTypes.Email || c.Type == "email");

        Assert.That(claim?.Value, Is.EqualTo(user.Email));
    }

    [Test]
    public void GenerateAccessToken_ValidUser_ContainsNameClaim()
    {
        var user = BuildUser();

        var token = _sut.GenerateAccessToken(user);
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        var claim = parsed.Claims.FirstOrDefault(c =>
            c.Type == ClaimTypes.Name || c.Type == "unique_name");

        Assert.That(claim?.Value, Is.EqualTo(user.Name));
    }

    [Test]
    public void GenerateAccessToken_ValidUser_ExpiresInApproximately60Minutes()
    {
        var user = BuildUser();
        var before = DateTime.UtcNow.AddMinutes(59);
        var after = DateTime.UtcNow.AddMinutes(61);

        var token = _sut.GenerateAccessToken(user);
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.That(parsed.ValidTo, Is.InRange(before, after));
    }

    [Test]
    public void GenerateAccessToken_ValidUser_HasCorrectIssuer()
    {
        var user = BuildUser();

        var token = _sut.GenerateAccessToken(user);
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.That(parsed.Issuer, Is.EqualTo(ValidIssuer));
    }

    [Test]
    public void GenerateAccessToken_ValidUser_HasCorrectAudience()
    {
        var user = BuildUser();

        var token = _sut.GenerateAccessToken(user);
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.That(parsed.Audiences, Does.Contain(ValidAudience));
    }

    [Test]
    public void GenerateAccessToken_TwoDifferentUsers_ReturnsDifferentTokens()
    {
        var user1 = BuildUser();
        var user2 = BuildUser();

        var token1 = _sut.GenerateAccessToken(user1);
        var token2 = _sut.GenerateAccessToken(user2);

        Assert.That(token1, Is.Not.EqualTo(token2));
    }
}
