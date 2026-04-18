using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Entities;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class ForgotPasswordUseCaseTests
{
    private Mock<IUserRepository> _userRepo;
    private Mock<IPasswordResetTokenRepository> _resetTokenRepo;
    private Mock<IEmailService> _emailService;
    private ForgotPasswordUseCase _sut;

    private User _validUser;

    [SetUp]
    public void SetUp()
    {
        _userRepo = new Mock<IUserRepository>();
        _resetTokenRepo = new Mock<IPasswordResetTokenRepository>();
        _emailService = new Mock<IEmailService>();
        _sut = new ForgotPasswordUseCase(_userRepo.Object, _resetTokenRepo.Object, _emailService.Object);

        _validUser = new User
        {
            Id = Guid.NewGuid(),
            Name = "John Doe",
            Email = "john@example.com",
            PasswordHash = "hash"
        };

        _userRepo.Setup(r => r.GetByEmailAsync("john@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_validUser);
        _resetTokenRepo.Setup(r => r.InvalidateAllForUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _resetTokenRepo.Setup(r => r.AddAsync(It.IsAny<PasswordResetToken>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _emailService.Setup(e => e.SendPasswordResetEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [Test]
    public async Task ForgotPassword_ExistingUser_SendsResetEmail()
    {
        await _sut.ExecuteAsync("john@example.com", "https://app.example.com");

        _emailService.Verify(
            e => e.SendPasswordResetEmailAsync("john@example.com", It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task ForgotPassword_ExistingUser_InvalidatesPreviousTokens()
    {
        await _sut.ExecuteAsync("john@example.com", "https://app.example.com");

        _resetTokenRepo.Verify(
            r => r.InvalidateAllForUserAsync(_validUser.Id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task ForgotPassword_ExistingUser_AddsNewResetToken()
    {
        await _sut.ExecuteAsync("john@example.com", "https://app.example.com");

        _resetTokenRepo.Verify(
            r => r.AddAsync(It.IsAny<PasswordResetToken>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task ForgotPassword_ExistingUser_NewTokenExpiresInTwoHours()
    {
        var before = DateTime.UtcNow.AddHours(2).AddSeconds(-5);

        PasswordResetToken? added = null;
        _resetTokenRepo.Setup(r => r.AddAsync(It.IsAny<PasswordResetToken>(), It.IsAny<CancellationToken>()))
            .Callback<PasswordResetToken, CancellationToken>((t, _) => added = t)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync("john@example.com", "https://app.example.com");

        var after = DateTime.UtcNow.AddHours(2).AddSeconds(5);
        Assert.That(added!.ExpiresAt, Is.InRange(before, after));
    }

    [Test]
    public async Task ForgotPassword_ExistingUser_ResetLinkContainsBaseUrlAndToken()
    {
        string? sentLink = null;
        _emailService.Setup(e => e.SendPasswordResetEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, CancellationToken>((_, link, _) => sentLink = link)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync("john@example.com", "https://app.example.com");

        Assert.That(sentLink, Does.StartWith("https://app.example.com/reset-password?token="));
    }

    [Test]
    public async Task ForgotPassword_EmailNotFound_DoesNotThrowException()
    {
        _userRepo.Setup(r => r.GetByEmailAsync("notfound@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        Assert.DoesNotThrowAsync(() => _sut.ExecuteAsync("notfound@example.com", "https://app.example.com"));

        await Task.CompletedTask;
    }

    [Test]
    public async Task ForgotPassword_EmailNotFound_DoesNotSendEmail()
    {
        _userRepo.Setup(r => r.GetByEmailAsync("notfound@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        await _sut.ExecuteAsync("notfound@example.com", "https://app.example.com");

        _emailService.Verify(
            e => e.SendPasswordResetEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task ForgotPassword_EmailNotFound_DoesNotCreateToken()
    {
        _userRepo.Setup(r => r.GetByEmailAsync("notfound@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        await _sut.ExecuteAsync("notfound@example.com", "https://app.example.com");

        _resetTokenRepo.Verify(
            r => r.AddAsync(It.IsAny<PasswordResetToken>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task ForgotPassword_EmailWithMixedCase_NormalizesBeforeLookup()
    {
        _userRepo.Setup(r => r.GetByEmailAsync("john@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_validUser);

        await _sut.ExecuteAsync("  JOHN@EXAMPLE.COM  ", "https://app.example.com");

        _userRepo.Verify(r => r.GetByEmailAsync("john@example.com", It.IsAny<CancellationToken>()), Times.Once);
    }
}
