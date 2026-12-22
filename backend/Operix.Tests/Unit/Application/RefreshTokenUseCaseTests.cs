using Moq;
using Operix.Application.Helpers;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class RefreshTokenUseCaseTests : AuthTestBase
{
    private const string RawToken = "raw-refresh-token";
    private RefreshTokenUseCase _sut = null!;
    private RefreshToken _stored = null!;
    private User _user = null!;

    [SetUp]
    public void SetUp()
    {
        _user = NewUser();
        _stored = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = _user.Id,
            TokenHash = SecureToken.Hash(RawToken),
            FamilyId = Guid.NewGuid(),
            ExpiresAt = DateTime.UtcNow.AddDays(1)
        };

        RefreshTokenRepo.Setup(r => r.GetByHashAsync(_stored.TokenHash, It.IsAny<CancellationToken>())).ReturnsAsync(_stored);
        RefreshTokenRepo.Setup(r => r.TryRevokeAsync(_stored.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        UserRepo.Setup(r => r.GetByIdAsync(_user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_user);

        _sut = new RefreshTokenUseCase(RefreshTokenRepo.Object, UserRepo.Object, TokenIssuer, UnitOfWork);
    }

    [Test]
    public async Task Refresh_ActiveToken_RotatesWithinSameFamily()
    {
        var result = await _sut.ExecuteAsync(RawToken);

        Assert.That(result.RefreshToken, Is.Not.EqualTo(RawToken));
        Assert.That(IssuedTokens.Single().FamilyId, Is.EqualTo(_stored.FamilyId));
        RefreshTokenRepo.Verify(r => r.TryRevokeAsync(_stored.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Refresh_UnknownToken_ThrowsUnauthorized()
    {
        Assert.ThrowsAsync<UnauthorizedException>(() => _sut.ExecuteAsync("unknown"));
    }

    [Test]
    public void Refresh_ExpiredToken_ThrowsUnauthorized()
    {
        _stored.ExpiresAt = DateTime.UtcNow.AddSeconds(-1);

        Assert.ThrowsAsync<UnauthorizedException>(() => _sut.ExecuteAsync(RawToken));
        Assert.That(IssuedTokens, Is.Empty);
    }

    [Test]
    public void Refresh_ReusedRevokedToken_RevokesWholeFamily()
    {
        _stored.RevokedAt = DateTime.UtcNow.AddMinutes(-1);

        Assert.ThrowsAsync<UnauthorizedException>(() => _sut.ExecuteAsync(RawToken));

        RefreshTokenRepo.Verify(r => r.RevokeFamilyAsync(_stored.FamilyId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(IssuedTokens, Is.Empty);
    }

    [Test]
    public void Refresh_ConcurrentRotationLost_RevokesFamilyAndThrows()
    {
        RefreshTokenRepo.Setup(r => r.TryRevokeAsync(_stored.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        Assert.ThrowsAsync<UnauthorizedException>(() => _sut.ExecuteAsync(RawToken));

        RefreshTokenRepo.Verify(r => r.RevokeFamilyAsync(_stored.FamilyId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(IssuedTokens, Is.Empty);
    }
}
