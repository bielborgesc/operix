using System.Security.Cryptography;
using Operix.Infrastructure.Services;

namespace Operix.Tests.Unit.Infrastructure;

[TestFixture]
public class JwtSecretPolicyTests
{
    [Test]
    public void RandomSecretOf48Bytes_IsAccepted()
    {
        Assert.That(JwtOptions.IsAcceptableSecret(Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))), Is.True);
    }

    [TestCase("")]
    [TestCase("short-secret")]
    public void EmptyOrShortSecret_IsRejected(string secret)
    {
        Assert.That(JwtOptions.IsAcceptableSecret(secret), Is.False);
    }

    [TestCase("troque_por_string_longa_e_aleatoria_aqui")]
    [TestCase("TROQUE-ESTE-VALOR-POR-UM-SEGREDO-BEM-LONGO")]
    [TestCase("CHANGE_ME_CHANGE_ME_CHANGE_ME_CHANGE_ME")]
    [TestCase("please-changeme-before-going-to-production")]
    [TestCase("change-me-change-me-change-me-change-me-123")]
    [TestCase("sua-chave-secreta-minimo-32-caracteres")]
    public void KnownPlaceholder_IsRejectedEvenWhenLongEnough(string secret)
    {
        Assert.That(JwtOptions.IsAcceptableSecret(secret), Is.False);
    }
}
