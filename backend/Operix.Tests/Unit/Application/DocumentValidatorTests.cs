using Operix.Application.Helpers;

namespace Operix.Tests.Unit.Application;

[TestFixture]
public class DocumentValidatorTests
{
    [TestCase("529.982.247-25", true)]
    [TestCase("52998224725", true)]
    [TestCase("000.000.000-00", false)]
    [TestCase("111.111.111-11", false)]
    [TestCase("123.456.789-00", false)]
    [TestCase("", false)]
    [TestCase("123", false)]
    public void IsValidCpf_ReturnsExpected(string cpf, bool expected)
    {
        Assert.That(DocumentValidator.IsValidCpf(cpf), Is.EqualTo(expected));
    }

    [TestCase("11.222.333/0001-81", true)]
    [TestCase("11222333000181", true)]
    [TestCase("11.111.111/1111-11", false)]
    [TestCase("00.000.000/0000-00", false)]
    [TestCase("12.345.678/0001-00", false)]
    [TestCase("", false)]
    public void IsValidCnpj_ReturnsExpected(string cnpj, bool expected)
    {
        Assert.That(DocumentValidator.IsValidCnpj(cnpj), Is.EqualTo(expected));
    }
}
