using Operix.Domain.Entities;

namespace Operix.Tests.Unit.Domain;

[TestFixture]
public class RefreshTokenTests
{
    [Test]
    public void IsActive_NotRevokedAndNotExpired_ReturnsTrue()
    {
        var token = new RefreshToken
        {
            RevokedAt = null,
            ExpiresAt = DateTime.UtcNow.AddHours(1)
        };

        Assert.That(token.IsActive, Is.True);
    }

    [Test]
    public void IsActive_Revoked_ReturnsFalse()
    {
        var token = new RefreshToken
        {
            RevokedAt = DateTime.UtcNow.AddMinutes(-5),
            ExpiresAt = DateTime.UtcNow.AddHours(1)
        };

        Assert.That(token.IsActive, Is.False);
    }

    [Test]
    public void IsActive_Expired_ReturnsFalse()
    {
        var token = new RefreshToken
        {
            RevokedAt = null,
            ExpiresAt = DateTime.UtcNow.AddSeconds(-1)
        };

        Assert.That(token.IsActive, Is.False);
    }

    [Test]
    public void IsActive_RevokedAndExpired_ReturnsFalse()
    {
        var token = new RefreshToken
        {
            RevokedAt = DateTime.UtcNow.AddDays(-1),
            ExpiresAt = DateTime.UtcNow.AddDays(-1)
        };

        Assert.That(token.IsActive, Is.False);
    }

    [Test]
    public void IsActive_ExpiresExactlyNow_ReturnsFalse()
    {
        var token = new RefreshToken
        {
            RevokedAt = null,
            ExpiresAt = DateTime.UtcNow
        };

        Assert.That(token.IsActive, Is.False);
    }
}
