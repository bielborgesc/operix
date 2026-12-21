using Moq;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Entities;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class ForgotPasswordUseCaseTests : AuthTestBase
{
    private Mock<IPasswordResetTokenRepository> _resetRepo = null!;
    private Mock<IEmailService> _email = null!;
    private Mock<ILinkBuilder> _links = null!;
    private ForgotPasswordUseCase _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _resetRepo = new Mock<IPasswordResetTokenRepository>();
        _email = new Mock<IEmailService>();
        _links = new Mock<ILinkBuilder>();
        _links.Setup(l => l.PasswordResetLink(It.IsAny<string>())).Returns<string>(t => $"https://app.example/reset-password?token={t}");
        _sut = new ForgotPasswordUseCase(UserRepo.Object, _resetRepo.Object, _email.Object, _links.Object, AttemptLimiter.Object);
    }

    [Test]
    public async Task Forgot_KnownEmail_StoresOnlyHashAndSendsLinkWithRawToken()
    {
        var user = NewUser();
        UserRepo.Setup(r => r.GetByEmailAsync(user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        PasswordResetToken? stored = null;
        _resetRepo.Setup(r => r.AddAsync(It.IsAny<PasswordResetToken>(), It.IsAny<CancellationToken>()))
            .Callback<PasswordResetToken, CancellationToken>((t, _) => stored = t);
        string? sentLink = null;
        _email.Setup(e => e.SendPasswordResetEmailAsync(user.Email, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, CancellationToken>((_, link, _) => sentLink = link);

        await _sut.ExecuteAsync(" JOHN@example.com ");

        var rawToken = sentLink!.Split("token=")[1];
        Assert.That(stored!.TokenHash, Is.EqualTo(SecureToken.Hash(rawToken)));
        Assert.That(stored.TokenHash, Is.Not.EqualTo(rawToken));
        _resetRepo.Verify(r => r.InvalidateAllForUserAsync(user.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Forgot_EveryRequestIsCountedEvenForUnknownEmail()
    {
        await _sut.ExecuteAsync(" Ninguem@Example.com ");

        AttemptLimiter.Verify(l => l.Register(AttemptKind.PasswordResetRequest, "ninguem@example.com"), Times.Once);
    }

    [Test]
    public async Task Forgot_EmailOverLimit_SendsNothingButAnswersTheSame()
    {
        var user = NewUser();
        UserRepo.Setup(r => r.GetByEmailAsync(user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        AttemptLimiter.Setup(l => l.RetryAfter(AttemptKind.PasswordResetRequest, user.Email)).Returns(TimeSpan.FromMinutes(3));

        await _sut.ExecuteAsync(user.Email);

        _email.Verify(e => e.SendPasswordResetEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _resetRepo.Verify(r => r.AddAsync(It.IsAny<PasswordResetToken>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Forgot_UnknownEmail_SendsNothing()
    {
        await _sut.ExecuteAsync("ninguem@example.com");

        _email.Verify(e => e.SendPasswordResetEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _resetRepo.Verify(r => r.AddAsync(It.IsAny<PasswordResetToken>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
