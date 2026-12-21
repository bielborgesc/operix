using Moq;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Entities;
using Operix.Tests.Support;

namespace Operix.Tests.Unit.Application;

/// <summary>Shared mocks for the authentication use cases.</summary>
public abstract class AuthTestBase
{
    protected Mock<IUserRepository> UserRepo = null!;
    protected Mock<IRefreshTokenRepository> RefreshTokenRepo = null!;
    protected Mock<IJwtService> JwtService = null!;
    protected Mock<IPasswordHasher> PasswordHasher = null!;
    protected ImmediateUnitOfWork UnitOfWork = null!;
    protected AuthTokenIssuer TokenIssuer = null!;
    protected Mock<IAttemptLimiter> AttemptLimiter = null!;
    protected readonly List<RefreshToken> IssuedTokens = [];

    [SetUp]
    public void SetUpAuthMocks()
    {
        UserRepo = new Mock<IUserRepository>();
        RefreshTokenRepo = new Mock<IRefreshTokenRepository>();
        JwtService = new Mock<IJwtService>();
        PasswordHasher = new Mock<IPasswordHasher>();
        UnitOfWork = new ImmediateUnitOfWork();
        AttemptLimiter = new Mock<IAttemptLimiter>();
        IssuedTokens.Clear();

        JwtService.Setup(j => j.GenerateAccessToken(It.IsAny<User>())).Returns("access-token");
        RefreshTokenRepo.Setup(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Callback<RefreshToken, CancellationToken>((token, _) => IssuedTokens.Add(token))
            .Returns(Task.CompletedTask);

        TokenIssuer = new AuthTokenIssuer(JwtService.Object, RefreshTokenRepo.Object);
    }

    protected static User NewUser(string email = "john@example.com") => new()
    {
        Id = Guid.NewGuid(),
        Name = "John Doe",
        Email = email,
        PasswordHash = "hashed-password"
    };
}
