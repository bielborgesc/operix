using Moq;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class ResetPasswordUseCaseTests : AuthTestBase
{
    private const string RawToken = "reset-token";
    private Mock<IPasswordResetTokenRepository> _resetRepo = null!;
    private PasswordResetToken _token = null!;
    private User _user = null!;
    private ResetPasswordUseCase _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _user = NewUser();
        _token = new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            UserId = _user.Id,
            TokenHash = SecureToken.Hash(RawToken),
            ExpiresAt = DateTime.UtcNow.AddHours(1)
        };
        _resetRepo = new Mock<IPasswordResetTokenRepository>();
        _resetRepo.Setup(r => r.GetByHashAsync(_token.TokenHash, It.IsAny<CancellationToken>())).ReturnsAsync(_token);
        _resetRepo.Setup(r => r.TryMarkUsedAsync(_token.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        UserRepo.Setup(r => r.GetByIdAsync(_user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_user);
        PasswordHasher.Setup(h => h.Hash("novaSenha123")).Returns("new-hash");

        _sut = new ResetPasswordUseCase(_resetRepo.Object, UserRepo.Object, RefreshTokenRepo.Object, PasswordHasher.Object, UnitOfWork);
    }

    [Test]
    public async Task Reset_ValidToken_ChangesPasswordAndRevokesAllSessions()
    {
        await _sut.ExecuteAsync(RawToken, "novaSenha123");

        Assert.That(_user.PasswordHash, Is.EqualTo("new-hash"));
        RefreshTokenRepo.Verify(r => r.RevokeAllForUserAsync(_user.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(UnitOfWork.Calls, Is.EqualTo(1));
    }

    [Test]
    public void Reset_TokenAlreadyUsedConcurrently_Throws()
    {
        _resetRepo.Setup(r => r.TryMarkUsedAsync(_token.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(RawToken, "novaSenha123"));
        UserRepo.Verify(r => r.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Reset_ExpiredToken_Throws()
    {
        _token.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(RawToken, "novaSenha123"));
    }

    [Test]
    public void Reset_UnknownToken_Throws()
    {
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync("other", "novaSenha123"));
    }

    [Test]
    public void Reset_WeakPassword_Throws()
    {
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(RawToken, "fraca"));
    }
}
