using Moq;
using Operix.Application.DTOs.Users;
using Operix.Application.UseCases.Users;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class ChangePasswordUseCaseTests : AuthTestBase
{
    [Test]
    public async Task ChangePassword_Valid_RevokesOtherSessionsAndIssuesNewToken()
    {
        var user = NewUser();
        UserRepo.Setup(r => r.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        PasswordHasher.Setup(h => h.Verify("antiga123", user.PasswordHash)).Returns(true);
        PasswordHasher.Setup(h => h.Hash("novaSenha123")).Returns("new-hash");
        var sut = new ChangePasswordUseCase(UserRepo.Object, RefreshTokenRepo.Object, PasswordHasher.Object, TokenIssuer, UnitOfWork);

        var result = await sut.ExecuteAsync(user.Id, new ChangePasswordRequest("antiga123", "novaSenha123"));

        Assert.That(user.PasswordHash, Is.EqualTo("new-hash"));
        RefreshTokenRepo.Verify(r => r.RevokeAllForUserAsync(user.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.That(result.RefreshToken, Is.Not.Empty);
    }

    [Test]
    public void ChangePassword_WrongCurrentPassword_Throws()
    {
        var user = NewUser();
        UserRepo.Setup(r => r.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var sut = new ChangePasswordUseCase(UserRepo.Object, RefreshTokenRepo.Object, PasswordHasher.Object, TokenIssuer, UnitOfWork);

        Assert.ThrowsAsync<BusinessException>(() => sut.ExecuteAsync(user.Id, new ChangePasswordRequest("x", "novaSenha123")));
        RefreshTokenRepo.Verify(r => r.RevokeAllForUserAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
