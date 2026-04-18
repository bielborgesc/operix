using Moq;
using Operix.Application.DTOs.Auth;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class LoginUseCaseTests
{
    private Mock<IUserRepository> _userRepo;
    private Mock<IRefreshTokenRepository> _refreshTokenRepo;
    private Mock<IJwtService> _jwtService;
    private Mock<IPasswordHasher> _passwordHasher;
    private LoginUseCase _sut;

    private User _validUser;

    [SetUp]
    public void SetUp()
    {
        _userRepo = new Mock<IUserRepository>();
        _refreshTokenRepo = new Mock<IRefreshTokenRepository>();
        _jwtService = new Mock<IJwtService>();
        _passwordHasher = new Mock<IPasswordHasher>();
        _sut = new LoginUseCase(_userRepo.Object, _refreshTokenRepo.Object, _jwtService.Object, _passwordHasher.Object);

        _validUser = new User
        {
            Id = Guid.NewGuid(),
            Name = "John Doe",
            Email = "john@example.com",
            PasswordHash = "hashed-password",
            FailedLoginAttempts = 0,
            LockoutUntil = null
        };

        _userRepo.Setup(r => r.GetByEmailAsync("john@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_validUser);
        _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _refreshTokenRepo.Setup(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _passwordHasher.Setup(h => h.Verify("correctpassword", "hashed-password")).Returns(true);
        _passwordHasher.Setup(h => h.Verify("wrongpassword", "hashed-password")).Returns(false);
        _jwtService.Setup(j => j.GenerateAccessToken(It.IsAny<User>())).Returns("access-token");
        _jwtService.Setup(j => j.GenerateRefreshToken()).Returns("refresh-token");
    }

    [Test]
    public async Task Login_ValidCredentials_ReturnsAuthResponse()
    {
        var request = new LoginRequest("john@example.com", "correctpassword");

        var result = await _sut.ExecuteAsync(request);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.AccessToken, Is.EqualTo("access-token"));
        Assert.That(result.RefreshToken, Is.EqualTo("refresh-token"));
        Assert.That(result.UserName, Is.EqualTo("John Doe"));
    }

    [Test]
    public async Task Login_ValidCredentials_ResetsFailedAttemptsAndLockout()
    {
        _validUser.FailedLoginAttempts = 3;
        _validUser.LockoutUntil = null;

        User? updated = null;
        _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => updated = u)
            .Returns(Task.CompletedTask);

        var request = new LoginRequest("john@example.com", "correctpassword");
        await _sut.ExecuteAsync(request);

        Assert.That(updated!.FailedLoginAttempts, Is.EqualTo(0));
        Assert.That(updated.LockoutUntil, Is.Null);
    }

    [Test]
    public async Task Login_EmailWithMixedCase_NormalizesBeforeLookup()
    {
        _userRepo.Setup(r => r.GetByEmailAsync("john@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_validUser);

        var request = new LoginRequest("  JOHN@EXAMPLE.COM  ", "correctpassword");
        var result = await _sut.ExecuteAsync(request);

        Assert.That(result, Is.Not.Null);
        _userRepo.Verify(r => r.GetByEmailAsync("john@example.com", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Login_UserNotFound_ThrowsBusinessException()
    {
        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var request = new LoginRequest("notfound@example.com", "anypassword");

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(request));
        Assert.That(ex!.Message, Is.EqualTo("E-mail ou senha incorretos."));
    }

    [Test]
    public void Login_WrongPassword_ThrowsBusinessException()
    {
        var request = new LoginRequest("john@example.com", "wrongpassword");

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(request));
        Assert.That(ex!.Message, Is.EqualTo("E-mail ou senha incorretos."));
    }

    [Test]
    public async Task Login_WrongPassword_IncrementsFailedAttempts()
    {
        _validUser.FailedLoginAttempts = 0;

        User? updated = null;
        _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => updated = u)
            .Returns(Task.CompletedTask);

        var request = new LoginRequest("john@example.com", "wrongpassword");
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(request));

        await Task.Delay(10);
        Assert.That(updated!.FailedLoginAttempts, Is.EqualTo(1));
    }

    [Test]
    public async Task Login_FifthWrongPassword_SetsLockoutAndResetsCounter()
    {
        _validUser.FailedLoginAttempts = 4;

        User? updated = null;
        _userRepo.Setup(r => r.UpdateAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => updated = u)
            .Returns(Task.CompletedTask);

        var before = DateTime.UtcNow.AddMinutes(15).AddSeconds(-5);
        var request = new LoginRequest("john@example.com", "wrongpassword");
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(request));

        await Task.Delay(10);
        var after = DateTime.UtcNow.AddMinutes(15).AddSeconds(5);

        Assert.That(updated!.FailedLoginAttempts, Is.EqualTo(0));
        Assert.That(updated.LockoutUntil, Is.Not.Null);
        Assert.That(updated.LockoutUntil!.Value, Is.InRange(before, after));
    }

    [Test]
    public void Login_AccountLocked_ThrowsBusinessExceptionWithRemainingTime()
    {
        _validUser.LockoutUntil = DateTime.UtcNow.AddMinutes(10);

        var request = new LoginRequest("john@example.com", "correctpassword");

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(request));
        Assert.That(ex!.Message, Does.Contain("bloqueada"));
        Assert.That(ex.Message, Does.Contain("minuto"));
    }

    [Test]
    public void Login_AccountLockoutExpired_AllowsLogin()
    {
        _validUser.LockoutUntil = DateTime.UtcNow.AddMinutes(-1);

        var request = new LoginRequest("john@example.com", "correctpassword");

        Assert.DoesNotThrowAsync(() => _sut.ExecuteAsync(request));
    }

    [Test]
    public async Task Login_ValidCredentials_AddsRefreshToken()
    {
        var request = new LoginRequest("john@example.com", "correctpassword");

        await _sut.ExecuteAsync(request);

        _refreshTokenRepo.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Login_WrongPassword_DoesNotAddRefreshToken()
    {
        var request = new LoginRequest("john@example.com", "wrongpassword");

        try { await _sut.ExecuteAsync(request); } catch (BusinessException) { }

        _refreshTokenRepo.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
