using Operix.Domain.Exceptions;

namespace Operix.Domain.Common;

/// <summary>
/// Money rules shared by every module: amounts are always stored with two decimal places
/// and rounded half away from zero, the way Brazilian invoices and receipts are calculated.
/// </summary>
public static class Money
{
    // Keeps every total far below the numeric(18,2) column limit, so arithmetic never overflows.
    public const decimal MaxAmount = 999_999_999.99m;

    private static readonly System.Globalization.CultureInfo Brazil = new("pt-BR");

    /// <summary>Formats an amount for messages shown to the user, e.g. "R$ 1.234,50".</summary>
    public static string Format(decimal value) => $"R$ {value.ToString("N2", Brazil)}";

    public static decimal Round(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Splits a total into equal installments. The rounding difference goes to the last one,
    /// so the installments always add up to the exact total.
    /// </summary>
    public static IReadOnlyList<decimal> Split(decimal total, int parts)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(parts, 1);

        var installment = Math.Round(total / parts, 2, MidpointRounding.ToZero);
        var result = Enumerable.Repeat(installment, parts).ToList();
        result[^1] = total - installment * (parts - 1);
        return result;
    }

    public static void EnsureValidAmount(decimal amount, string fieldName)
    {
        if (amount < 0)
            throw new BusinessException($"{fieldName} não pode ser negativo.");
        if (amount > MaxAmount)
            throw new BusinessException($"{fieldName} excede o limite permitido.");
        // The database keeps cents only; a fraction of a cent would be rounded silently there.
        if (amount != Round(amount))
            throw new BusinessException($"{fieldName} aceita no máximo duas casas decimais.");
    }
}
