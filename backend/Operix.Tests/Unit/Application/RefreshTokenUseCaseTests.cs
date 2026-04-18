using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class RefreshTokenUseCaseTests
{
    private Mock<IRefreshTokenRepository> _refreshTokenRepo;
    private Mock<IUserRepository> _userRepo;
    private Mock<IJwtService> _jwtService;
    private RefreshTokenUseCase _sut;

    private User _validUser;
    private RefreshToken _activeToken;

    [SetUp]
    public void SetUp()
    {
        _refreshTokenRepo = new Mock<IRefreshTokenRepository>();
        _userRepo = new Mock<IUserRepository>();
        _jwtService = new Mock<IJwtService>();
        _sut = new RefreshTokenUseCase(_refreshTokenRepo.Object, _userRepo.Object, _jwtService.Object);

        _validUser = new User
        {
            Id = Guid.NewGuid(),
            Name = "John Doe",
            Email = "john@example.com",
            PasswordHash = "hash"
        };

        _activeToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = _validUser.Id,
            Token = "valid-raw-token",
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            RevokedAt = null,
            CreatedAt = DateTime.UtcNow
        };

        _refreshTokenRepo.Setup(r => r.GetByTokenAsync("valid-raw-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_activeToken);
        _refreshTokenRepo.Setup(r => r.UpdateAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _refreshTokenRepo.Setup(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _userRepo.Setup(r => r.GetByIdAsync(_validUser.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_validUser);
        _jwtService.Setup(j => j.GenerateAccessToken(It.IsAny<User>())).Returns("new-access-token");
        _jwtService.Setup(j => j.GenerateRefreshToken()).Returns("new-refresh-token");
    }

    [Test]
    public async Task RefreshToken_ActiveToken_ReturnsNewAuthResponse()
    {
        var result = await _sut.ExecuteAsync("valid-raw-token");

        Assert.That(result, Is.Not.Null);
        Assert.That(result.AccessToken, Is.EqualTo("new-access-token"));
        Assert.That(result.RefreshToken, Is.EqualTo("new-refresh-token"));
    }

    [Test]
    public async Task RefreshToken_ActiveToken_RevokesOldToken()
    {
        RefreshToken? updated = null;
        _refreshTokenRepo.Setup(r => r.UpdateAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Callback<RefreshToken, CancellationToken>((t, _) => updated = t)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync("valid-raw-token");

        Assert.That(updated!.RevokedAt, Is.Not.Null);
    }

    [Test]
    public async Task RefreshToken_ActiveToken_AddsNewRefreshToken()
    {
        await _sut.ExecuteAsync("valid-raw-token");

        _refreshTokenRepo.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task RefreshToken_ActiveToken_ReturnsCorrectUserInfo()
    {
        var result = await _sut.ExecuteAsync("valid-raw-token");

        Assert.That(result.UserId, Is.EqualTo(_validUser.Id));
        Assert.That(result.UserName, Is.EqualTo(_validUser.Name));
        Assert.That(result.UserEmail, Is.EqualTo(_validUser.Email));
    }

    [Test]
    public void RefreshToken_TokenNotFound_ThrowsBusinessException()
    {
        _refreshTokenRepo.Setup(r => r.GetByTokenAsync("nonexistent", It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshToken?)null);

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync("nonexistent"));
        Assert.That(ex!.Message, Does.Contain("inválido"));
    }

    [Test]
    public void RefreshToken_RevokedToken_ThrowsBusinessException()
    {
        _activeToken.RevokedAt = DateTime.UtcNow.AddMinutes(-30);

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync("valid-raw-token"));
        Assert.That(ex!.Message, Does.Contain("inválido"));
    }

    [Test]
    public void RefreshToken_ExpiredToken_ThrowsBusinessException()
    {
        _activeToken.ExpiresAt = DateTime.UtcNow.AddDays(-1);

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync("valid-raw-token"));
        Assert.That(ex!.Message, Does.Contain("inválido"));
    }

    [Test]
    public void RefreshToken_UserNotFound_ThrowsNotFoundException()
    {
        _userRepo.Setup(r => r.GetByIdAsync(_validUser.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync("valid-raw-token"));
    }
}
