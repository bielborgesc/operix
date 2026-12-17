using Moq;
using Operix.Application.DTOs.Auth;
using Operix.Application.Helpers;
using Operix.Application.UseCases.Auth;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class RegisterUseCaseTests : AuthTestBase
{
    private RegisterUseCase _sut = null!;

    [SetUp]
    public void SetUp()
    {
        PasswordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed");
        _sut = new RegisterUseCase(UserRepo.Object, PasswordHasher.Object, TokenIssuer);
    }

    [Test]
    public async Task Register_ValidRequest_StoresNormalizedEmailAndIssuesTokens()
    {
        User? saved = null;
        UserRepo.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) => saved = u);

        var result = await _sut.ExecuteAsync(new RegisterRequest(" Ana ", "  Ana@Example.COM ", "senha1234"));

        Assert.That(saved!.Email, Is.EqualTo("ana@example.com"));
        Assert.That(saved.Name, Is.EqualTo("Ana"));
        Assert.That(saved.PasswordHash, Is.EqualTo("hashed"));
        Assert.That(result.AccessToken, Is.EqualTo("access-token"));
        Assert.That(IssuedTokens.Single().TokenHash, Is.EqualTo(SecureToken.Hash(result.RefreshToken)));
    }

    [Test]
    public void Register_EmailInDifferentCase_ChecksDuplicateWithNormalizedEmail()
    {
        UserRepo.Setup(r => r.GetByEmailAsync("ana@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewUser("ana@example.com"));

        var ex = Assert.ThrowsAsync<BusinessException>(() =>
            _sut.ExecuteAsync(new RegisterRequest("Ana", "ANA@example.com", "senha1234")));

        Assert.That(ex!.Message, Is.EqualTo("E-mail já está em uso."));
    }

    [TestCase("")]
    [TestCase("sem-arroba")]
    [TestCase("a@b@c.com")]
    public void Register_InvalidEmail_Throws(string email)
    {
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(new RegisterRequest("Ana", email, "senha1234")));
    }

    [TestCase("curta1")]
    [TestCase("semnumeros")]
    public void Register_WeakPassword_Throws(string password)
    {
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(new RegisterRequest("Ana", "ana@example.com", password)));
    }

    [Test]
    public void Register_BlankName_Throws()
    {
        Assert.ThrowsAsync<BusinessException>(() => _sut.ExecuteAsync(new RegisterRequest(" ", "ana@example.com", "senha1234")));
    }
}
