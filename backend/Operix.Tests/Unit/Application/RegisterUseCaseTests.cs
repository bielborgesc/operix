using Moq;
using Operix.Application.DTOs.Auth;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class RegisterUseCaseTests
{
    private Mock<IUserRepository> _userRepo;
    private Mock<IRefreshTokenRepository> _refreshTokenRepo;
    private Mock<IJwtService> _jwtService;
    private Mock<IPasswordHasher> _passwordHasher;
    private RegisterUseCase _sut;

    [SetUp]
    public void SetUp()
    {
        _userRepo = new Mock<IUserRepository>();
        _refreshTokenRepo = new Mock<IRefreshTokenRepository>();
        _jwtService = new Mock<IJwtService>();
        _passwordHasher = new Mock<IPasswordHasher>();
        _sut = new RegisterUseCase(_userRepo.Object, _refreshTokenRepo.Object, _jwtService.Object, _passwordHasher.Object);

        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        _userRepo.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _refreshTokenRepo.Setup(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _jwtService.Setup(j => j.GenerateAccessToken(It.IsAny<User>())).Returns("access-token");
        _jwtService.Setup(j => j.GenerateRefreshToken()).Returns("refresh-token");
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed-password");
    }

    [Test]
    public async Task Register_ValidRequest_ReturnsAuthResponse()
    {
        var request = new RegisterRequest("John Doe", "john@example.com", "password1");

        var result = await _sut.ExecuteAsync(request);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.AccessToken, Is.EqualTo("access-token"));
        Assert.That(result.RefreshToken, Is.EqualTo("refresh-token"));
        Assert.That(result.UserName, Is.EqualTo("John Doe"));
        Assert.That(result.UserEmail, Is.EqualTo("john@example.com"));
    }

    [Test]
    public async Task Register_ValidRequest_NormalizesEmailToLowerTrimmed()
    {
        var request = new RegisterRequest("John", "  JOHN@EXAMPLE.COM  ", "password1");

        User? capturedUser = null;
        _userRepo.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => capturedUser = u)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(request);

        Assert.That(capturedUser!.Email, Is.EqualTo("john@example.com"));
    }

    [Test]
    public async Task Register_ValidRequest_HashesPassword()
    {
        var request = new RegisterRequest("John", "john@example.com", "password1");

        User? capturedUser = null;
        _userRepo.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => capturedUser = u)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(request);

        _passwordHasher.Verify(h => h.Hash("password1"), Times.Once);
        Assert.That(capturedUser!.PasswordHash, Is.EqualTo("hashed-password"));
    }

    [Test]
    public async Task Register_ValidRequest_AddsRefreshTokenWithSevenDayExpiry()
    {
        var request = new RegisterRequest("John", "john@example.com", "password1");
        var before = DateTime.UtcNow.AddDays(7).AddSeconds(-5);

        RefreshToken? capturedToken = null;
        _refreshTokenRepo.Setup(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Callback<RefreshToken, CancellationToken>((t, _) => capturedToken = t)
            .Returns(Task.CompletedTask);

        await _sut.ExecuteAsync(request);

        var after = DateTime.UtcNow.AddDays(7).AddSeconds(5);
        Assert.That(capturedToken!.ExpiresAt, Is.InRange(before, after));
    }

    [Test]
    public void Register_EmptyName_ThrowsBusinessException()
    {
        var request = new RegisterRequest("", "john@example.com", "password1");

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(request));
        Assert.That(ex!.Message, Does.Contain("Nome"));
    }

    [Test]
    public void Register_WhitespaceName_ThrowsBusinessException()
    {
        var request = new RegisterRequest("   ", "john@example.com", "password1");

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(request));
    }

    [Test]
    public void Register_InvalidEmail_NoAtSign_ThrowsBusinessException()
    {
        var request = new RegisterRequest("John", "invalidemail.com", "password1");

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(request));
        Assert.That(ex!.Message, Does.Contain("E-mail"));
    }

    [Test]
    public void Register_EmptyEmail_ThrowsBusinessException()
    {
        var request = new RegisterRequest("John", "", "password1");

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(request));
    }

    [Test]
    public void Register_PasswordTooShort_ThrowsBusinessException()
    {
        var request = new RegisterRequest("John", "john@example.com", "pass1");

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(request));
        Assert.That(ex!.Message, Does.Contain("8 caracteres"));
    }

    [Test]
    public void Register_PasswordExactlySevenChars_ThrowsBusinessException()
    {
        var request = new RegisterRequest("John", "john@example.com", "pass123");

        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(request));
    }

    [Test]
    public void Register_PasswordNoDigit_ThrowsBusinessException()
    {
        var request = new RegisterRequest("John", "john@example.com", "passwordonly");

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(request));
        Assert.That(ex!.Message, Does.Contain("número"));
    }

    [Test]
    public void Register_EmailAlreadyInUse_ThrowsBusinessException()
    {
        var existingUser = new User { Id = Guid.NewGuid(), Email = "john@example.com" };
        _userRepo.Setup(r => r.GetByEmailAsync("john@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        var request = new RegisterRequest("John", "john@example.com", "password1");

        var ex = Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(request));
        Assert.That(ex!.Message, Does.Contain("E-mail já está em uso"));
    }

    [Test]
    public async Task Register_ValidRequest_SetsCorrectUserId()
    {
        var request = new RegisterRequest("John", "john@example.com", "password1");

        var result = await _sut.ExecuteAsync(request);

        Assert.That(result.UserId, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public async Task Register_PasswordExactlyEightChars_Succeeds()
    {
        var request = new RegisterRequest("John", "john@example.com", "passw0rd");

        var result = await _sut.ExecuteAsync(request);

        Assert.That(result, Is.Not.Null);
    }
}
