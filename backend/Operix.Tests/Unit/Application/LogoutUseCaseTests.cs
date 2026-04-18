using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Entities;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class LogoutUseCaseTests
{
    private Mock<IRefreshTokenRepository> _refreshTokenRepo;
    private LogoutUseCase _sut;

    [SetUp]
    public void SetUp()
    {
        _refreshTokenRepo = new Mock<IRefreshTokenRepository>();
        _sut = new LogoutUseCase(_refreshTokenRepo.Object);

        _refreshTokenRepo.Setup(r => r.UpdateAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [Test]
    public async Task Logout_ActiveToken_RevokesToken()
    {
        var activeToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = "active-token",
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            RevokedAt = null
        };

        _refreshTokenRepo.Setup(r => r.GetByTokenAsync("active-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(activeToken);

        RefreshToken? updated = null;
        _refreshTokenRepo.Setup(r => r.UpdateAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Callback<RefreshToken, CancellationToken>((t, _) => updated = t)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync("active-token");

        Assert.That(updated!.RevokedAt, Is.Not.Null);
    }

    [Test]
    public async Task Logout_ActiveToken_CallsUpdateAsync()
    {
        var activeToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = "active-token",
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            RevokedAt = null
        };

        _refreshTokenRepo.Setup(r => r.GetByTokenAsync("active-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(activeToken);

        await _sut.ExecuteAsync("active-token");

        _refreshTokenRepo.Verify(r => r.UpdateAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Logout_TokenNotFound_DoesNotThrow()
    {
        _refreshTokenRepo.Setup(r => r.GetByTokenAsync("unknown-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshToken?)null);

        Assert.DoesNotThrowAsync(() => _sut.ExecuteAsync("unknown-token"));

        _refreshTokenRepo.Verify(r => r.UpdateAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Never);

        await Task.CompletedTask;
    }

    [Test]
    public async Task Logout_AlreadyRevokedToken_DoesNotThrowAndDoesNotUpdate()
    {
        var revokedToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = "revoked-token",
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            RevokedAt = DateTime.UtcNow.AddMinutes(-10)
        };

        _refreshTokenRepo.Setup(r => r.GetByTokenAsync("revoked-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(revokedToken);

        Assert.DoesNotThrowAsync(() => _sut.ExecuteAsync("revoked-token"));

        _refreshTokenRepo.Verify(r => r.UpdateAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Never);

        await Task.CompletedTask;
    }

    [Test]
    public async Task Logout_ExpiredToken_DoesNotThrowAndDoesNotUpdate()
    {
        var expiredToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = "expired-token",
            ExpiresAt = DateTime.UtcNow.AddDays(-1),
            RevokedAt = null
        };

        _refreshTokenRepo.Setup(r => r.GetByTokenAsync("expired-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expiredToken);

        Assert.DoesNotThrowAsync(() => _sut.ExecuteAsync("expired-token"));

        _refreshTokenRepo.Verify(r => r.UpdateAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Never);

        await Task.CompletedTask;
    }
}
