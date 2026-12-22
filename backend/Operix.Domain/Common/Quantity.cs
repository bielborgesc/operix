using Operix.Domain.Exceptions;

namespace Operix.Domain.Common;

/// <summary>
/// Stock and sale quantities. Products may be sold by weight or length, so quantities are
/// decimal, limited to three decimal places (grams, millimetres).
/// </summary>
public static class Quantity
{
    public const int MaxDecimals = 3;
    public const decimal Max = 1_000_000m;

    public static void EnsureValid(decimal value, string fieldName)
    {
        if (value < 0)
            throw new BusinessException($"{fieldName} não pode ser negativo.");
        if (value > Max)
            throw new BusinessException($"{fieldName} excede o limite permitido.");
        if (value != Math.Round(value, MaxDecimals))
            throw new BusinessException($"{fieldName} aceita no máximo {MaxDecimals} casas decimais.");
    }

    public static void EnsurePositive(decimal value, string fieldName)
    {
        if (value <= 0)
            throw new BusinessException($"{fieldName} deve ser maior que zero.");
        EnsureValid(value, fieldName);
    }

    /// <summary>Shows a quantity without trailing zeros: 1, 2.5, 0.125.</summary>
    public static string Format(decimal value) => value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
}
