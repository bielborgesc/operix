using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class ResetPasswordUseCaseTests
{
    private Mock<IPasswordResetTokenRepository> _resetTokenRepo;
    private Mock<IUserRepository> _userRepo;
    private Mock<IPasswordHasher> _passwordHasher;
    private ResetPasswordUseCase _sut;

    private User _validUser;
    private PasswordResetToken _validResetToken;

    [SetUp]
    public void SetUp()
    {
        _resetTokenRepo = new Mock<IPasswordResetTokenRepository>();
        _userRepo = new Mock<IUserRepository>();
        _passwordHasher = new Mock<IPasswordHasher>();
        _sut = new ResetPasswordUseCase(_resetTokenRepo.Object, _userRepo.Object, _passwordHasher.Object);

        _validUser = new User
        {
            Id = Guid.NewGuid(),
            Name = "John Doe",
            Email = "john@example.com",
            PasswordHash = "old-hash",
            FailedLoginAttempts = 3,
            LockoutUntil = DateTime.UtcNow.AddMinutes(10)
        };

        _validResetToken = new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            UserId = _validUser.Id,
            Token = "valid-reset-token",
            ExpiresAt = DateTime.UtcNow.AddHours(2),
            UsedAt = null,
            CreatedAt = DateTime.UtcNow
        };

        _resetTokenRepo.Setup(r => r.GetByTokenAsync("valid-reset-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_validResetToken);
        _resetTokenRepo.Setup(r => r.UpdateAsync(It.IsAny<PasswordResetToken>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _userRepo.Setup(r => r.GetByIdAsync(_validUser.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_validUser);
        _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("new-hash");
    }

    [Test]
    public async Task ResetPassword_ValidTokenAndPassword_UpdatesPasswordHash()
    {
        User? updated = null;
        _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => updated = u)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync("valid-reset-token", "newpassword1");

        _passwordHasher.Verify(h => h.Hash("newpassword1"), Times.Once);
        Assert.That(updated!.PasswordHash, Is.EqualTo("new-hash"));
    }

    [Test]
    public async Task ResetPassword_ValidTokenAndPassword_ResetsFailedAttemptsAndLockout()
    {
        User? updated = null;
        _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => updated = u)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync("valid-reset-token", "newpassword1");

        Assert.That(updated!.FailedLoginAttempts, Is.EqualTo(0));
        Assert.That(updated.LockoutUntil, Is.Null);
    }

    [Test]
    public async Task ResetPassword_ValidTokenAndPassword_MarksTokenAsUsed()
    {
        PasswordResetToken? updatedToken = null;
        _resetTokenRepo.Setup(r => r.UpdateAsync(It.IsAny<PasswordResetToken>(), It.IsAny<CancellationToken>()))
            .Callback<PasswordResetToken, CancellationToken>((t, _) => updatedToken = t)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync("valid-reset-token", "newpassword1");

        Assert.That(updatedToken!.UsedAt, Is.Not.Null);
    }

    [Test]
    public void ResetPassword_PasswordTooShort_ThrowsBusinessException()
    {
        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync("valid-reset-token", "pass1"));
        Assert.That(ex!.Message, Does.Contain("8 caracteres"));
    }

    [Test]
    public void ResetPassword_PasswordExactlySevenChars_ThrowsBusinessException()
    {
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync("valid-reset-token", "pass123"));
    }

    [Test]
    public void ResetPassword_PasswordNoDigit_ThrowsBusinessException()
    {
        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync("valid-reset-token", "passwordonly"));
        Assert.That(ex!.Message, Does.Contain("número"));
    }

    [Test]
    public void ResetPassword_TokenNotFound_ThrowsBusinessException()
    {
        _resetTokenRepo.Setup(r => r.GetByTokenAsync("nonexistent", It.IsAny<CancellationToken>()))
            .ReturnsAsync((PasswordResetToken?)null);

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync("nonexistent", "newpassword1"));
        Assert.That(ex!.Message, Does.Contain("inválido"));
    }

    [Test]
    public void ResetPassword_AlreadyUsedToken_ThrowsBusinessException()
    {
        _validResetToken.UsedAt = DateTime.UtcNow.AddMinutes(-30);

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync("valid-reset-token", "newpassword1"));
        Assert.That(ex!.Message, Does.Contain("inválido"));
    }

    [Test]
    public void ResetPassword_ExpiredToken_ThrowsBusinessException()
    {
        _validResetToken.ExpiresAt = DateTime.UtcNow.AddHours(-1);

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync("valid-reset-token", "newpassword1"));
        Assert.That(ex!.Message, Does.Contain("inválido"));
    }

    [Test]
    public void ResetPassword_UserNotFound_ThrowsNotFoundException()
    {
        _userRepo.Setup(r => r.GetByIdAsync(_validUser.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        Assert.ThrowsAsync<NotFoundException>(() => _sut.ExecuteAsync("valid-reset-token", "newpassword1"));
    }

    [Test]
    public async Task ResetPassword_PasswordExactlyEightChars_Succeeds()
    {
        await _sut.ExecuteAsync("valid-reset-token", "passw0rd");

        _userRepo.Verify(r => r.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void ResetPassword_ValidationFailsBeforeTokenLookup_NeverCallsGetByToken()
    {
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync("valid-reset-token", "short"));

        _resetTokenRepo.Verify(r => r.GetByTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
