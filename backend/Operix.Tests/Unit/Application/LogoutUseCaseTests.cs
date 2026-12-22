using Moq;
using Operix.Application.Helpers;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Entities;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class LogoutUseCaseTests : AuthTestBase
{
    [Test]
    public async Task Logout_KnownToken_RevokesIt()
    {
        var token = new RefreshToken { Id = Guid.NewGuid(), TokenHash = SecureToken.Hash("raw") };
        RefreshTokenRepo.Setup(r => r.GetByHashAsync(token.TokenHash, It.IsAny<CancellationToken>())).ReturnsAsync(token);

        await new LogoutUseCase(RefreshTokenRepo.Object).ExecuteAsync("raw");

        RefreshTokenRepo.Verify(r => r.TryRevokeAsync(token.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Logout_UnknownToken_DoesNothing()
    {
        await new LogoutUseCase(RefreshTokenRepo.Object).ExecuteAsync("unknown");

        RefreshTokenRepo.Verify(r => r.TryRevokeAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
