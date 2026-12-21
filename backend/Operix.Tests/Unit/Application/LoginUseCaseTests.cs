using Moq;
using Operix.Application.Common;
using Operix.Application.DTOs.Auth;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class LoginUseCaseTests : AuthTestBase
{
    private LoginUseCase _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new LoginUseCase(UserRepo.Object, PasswordHasher.Object, TokenIssuer, AttemptLimiter.Object);

    [Test]
    public async Task Login_ValidCredentials_IssuesTokensInNewFamily()
    {
        var user = NewUser();
        UserRepo.Setup(r => r.GetByEmailAsync("john@example.com", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        PasswordHasher.Setup(h => h.Verify("senha1234", user.PasswordHash)).Returns(true);

        var result = await _sut.ExecuteAsync(new LoginRequest(" JOHN@example.com ", "senha1234"));

        Assert.That(result.UserId, Is.EqualTo(user.Id));
        Assert.That(IssuedTokens.Single().FamilyId, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public void Login_WrongPassword_ThrowsGenericMessage()
    {
        var user = NewUser();
        UserRepo.Setup(r => r.GetByEmailAsync(user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        PasswordHasher.Setup(h => h.Verify(It.IsAny<string>(), user.PasswordHash)).Returns(false);

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(new LoginRequest(user.Email, "errada123")));

        Assert.That(ex!.Message, Is.EqualTo(LoginUseCase.InvalidCredentialsMessage));
        Assert.That(IssuedTokens, Is.Empty);
    }

    [Test]
    public void Login_UnknownEmail_StillVerifiesAPasswordAndThrowsSameMessage()
    {
        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(new LoginRequest("ninguem@example.com", "senha1234")));

        Assert.That(ex!.Message, Is.EqualTo(LoginUseCase.InvalidCredentialsMessage));
        // Same work as a real check, so the response time does not reveal that the e-mail is unknown.
        PasswordHasher.Verify(h => h.Verify("senha1234", It.IsAny<string>()), Times.Once);
    }

    [Test]
    public void Login_WrongPassword_RegistersFailureForTheEmail()
    {
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(new LoginRequest(" JOHN@example.com ", "errada123")));

        AttemptLimiter.Verify(l => l.Register(AttemptKind.FailedLogin, "john@example.com"), Times.Once);
    }

    [Test]
    public void Login_EmailOverFailureLimit_ThrowsTooManyAttemptsWithoutCheckingPassword()
    {
        AttemptLimiter.Setup(l => l.RetryAfter(AttemptKind.FailedLogin, "john@example.com")).Returns(TimeSpan.FromMinutes(7));

        var ex = Assert.ThrowsAsync<TooManyAttemptsException>(() => _sut.ExecuteAsync(new LoginRequest("john@example.com", "senha1234")));

        Assert.That(ex!.RetryAfter, Is.EqualTo(TimeSpan.FromMinutes(7)));
        PasswordHasher.Verify(h => h.Verify(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task Login_Success_DoesNotRegisterFailure()
    {
        var user = NewUser();
        UserRepo.Setup(r => r.GetByEmailAsync(user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        PasswordHasher.Setup(h => h.Verify("senha1234", user.PasswordHash)).Returns(true);

        await _sut.ExecuteAsync(new LoginRequest(user.Email, "senha1234"));

        AttemptLimiter.Verify(l => l.Register(It.IsAny<AttemptKind>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public void Login_ManyWrongPasswords_DoesNotLockTheAccount()
    {
        var user = NewUser();
        UserRepo.Setup(r => r.GetByEmailAsync(user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        PasswordHasher.Setup(h => h.Verify("errada123", user.PasswordHash)).Returns(false);
        PasswordHasher.Setup(h => h.Verify("senha1234", user.PasswordHash)).Returns(true);

        for (var i = 0; i < 10; i++)
            Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(new LoginRequest(user.Email, "errada123")));

        Assert.DoesNotThrowAsync(() => _sut.ExecuteAsync(new LoginRequest(user.Email, "senha1234")));
    }
}
