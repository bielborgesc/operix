using Operix.Domain.Common;
using Operix.Domain.Exceptions;

namespace Operix.Tests.Unit.Domain;

[TestFixture]
public class MoneyTests
{
    [TestCase(10.005, 10.01)]
    [TestCase(10.004, 10.00)]
    [TestCase(0.125, 0.13)]
    [TestCase(-0.125, -0.13)]
    public void Round_UsesHalfAwayFromZero(decimal value, decimal expected)
    {
        Assert.That(Money.Round(value), Is.EqualTo(expected));
    }

    [Test]
    public void Split_UnevenTotal_PutsDifferenceOnLastInstallment()
    {
        var parts = Money.Split(100m, 3);

        Assert.That(parts, Is.EqualTo(new[] { 33.33m, 33.33m, 33.34m }));
        Assert.That(parts.Sum(), Is.EqualTo(100m));
    }

    [Test]
    public void Split_EvenTotal_ReturnsEqualParts()
    {
        Assert.That(Money.Split(300m, 3), Is.EqualTo(new[] { 100m, 100m, 100m }));
    }

    [Test]
    public void Split_SmallTotal_KeepsEveryCent()
    {
        var parts = Money.Split(0.10m, 3);

        Assert.That(parts, Is.EqualTo(new[] { 0.03m, 0.03m, 0.04m }));
    }

    [Test]
    public void Split_ZeroParts_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Money.Split(10m, 0));
    }

    [TestCase(-0.01)]
    [TestCase(1_000_000_000)]
    public void EnsureValidAmount_OutOfRange_ThrowsBusinessException(decimal amount)
    {
        Assert.Throws<BusinessException>(() => Money.EnsureValidAmount(amount, "Valor"));
    }

    [TestCase(0)]
    [TestCase(999_999_999.99)]
    public void EnsureValidAmount_InRange_DoesNotThrow(decimal amount)
    {
        Assert.DoesNotThrow(() => Money.EnsureValidAmount(amount, "Valor"));
    }

    [TestCase(20.005)]
    [TestCase(0.001)]
    public void EnsureValidAmount_MoreThanTwoDecimals_ThrowsBecauseDatabaseWouldRoundIt(decimal amount)
    {
        Assert.Throws<BusinessException>(() => Money.EnsureValidAmount(amount, "Valor"));
    }

    [Test]
    public void EnsureValidAmount_TrailingZerosBeyondCents_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => Money.EnsureValidAmount(20.5000m, "Valor"));
    }
}
