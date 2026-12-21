using Operix.Domain.Common;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Domain.Entities;

/// <summary>
/// One opening-to-closing period of the company's cash register. Sales only happen while a
/// session is open, and at most one session per company is open at a time (RN-PDV-001/002).
/// </summary>
public class CashRegisterSession
{
    public const string AlreadyOpenMessage = "Já existe um caixa aberto.";

    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid OpenedByUserId { get; set; }
    public Guid? ClosedByUserId { get; set; }
    public decimal OpeningAmount { get; set; }
    public decimal? ClosingAmount { get; set; }
    public CashRegisterStatus Status { get; set; } = CashRegisterStatus.Open;
    public DateTime OpenedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    public Company Company { get; set; } = null!;
    public User OpenedByUser { get; set; } = null!;
    public User? ClosedByUser { get; set; }
    public ICollection<CashRegisterMovement> Movements { get; set; } = [];
    public ICollection<Sale> Sales { get; set; } = [];

    private IEnumerable<Sale> CompletedSales => Sales.Where(s => s.Status == SaleStatus.Completed);

    private decimal PaidWith(params PaymentMethod[] methods) => CompletedSales
        .SelectMany(s => s.Payments)
        .Where(p => methods.Contains(p.Method))
        .Sum(p => p.Amount);

    private decimal MovementTotal(CashRegisterMovementType type) =>
        Movements.Where(m => m.Type == type).Sum(m => m.Amount);

    /// <summary>RN-PDV-012: cash that should be in the drawer now.</summary>
    public decimal CashBalance => OpeningAmount
        + PaidWith(PaymentMethod.Cash)
        + MovementTotal(CashRegisterMovementType.Deposit)
        - MovementTotal(CashRegisterMovementType.Withdrawal);

    public static CashRegisterSession Open(Guid companyId, Guid userId, decimal openingAmount, DateTime now)
    {
        Money.EnsureValidAmount(openingAmount, "Valor inicial");

        var session = new CashRegisterSession
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            OpenedByUserId = userId,
            OpeningAmount = openingAmount,
            Status = CashRegisterStatus.Open,
            OpenedAt = now
        };
        session.Movements.Add(session.NewMovement(CashRegisterMovementType.Opening, openingAmount, "Abertura de caixa", userId, now));
        return session;
    }

    /// <summary>Withdrawal (sangria) or deposit (suprimento) of cash while the register is open.</summary>
    public CashRegisterMovement RegisterMovement(
        CashRegisterMovementType type, decimal amount, string? notes, Guid userId, DateTime now)
    {
        EnsureOpen("Somente é possível registrar movimentações em um caixa aberto.");
        if (type is not (CashRegisterMovementType.Withdrawal or CashRegisterMovementType.Deposit))
            throw new BusinessException("Tipo de movimentação inválido. Use 'Withdrawal' ou 'Deposit'.");
        if (amount <= 0)
            throw new BusinessException("O valor deve ser maior que zero.");
        Money.EnsureValidAmount(amount, "Valor");
        if (type == CashRegisterMovementType.Withdrawal && amount > CashBalance)
            throw new BusinessException($"Saldo insuficiente para sangria. Saldo em dinheiro: {Money.Format(CashBalance)}.");

        var trimmedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        var movement = NewMovement(type, amount, trimmedNotes, userId, now);
        Movements.Add(movement);
        return movement;
    }

    /// <summary>Closes the register with the cash counted by the operator.</summary>
    public CashRegisterMovement Close(Guid userId, decimal closingAmount, DateTime now)
    {
        EnsureOpen("O caixa já está fechado.");
        Money.EnsureValidAmount(closingAmount, "Valor contado");

        Status = CashRegisterStatus.Closed;
        ClosingAmount = closingAmount;
        ClosedAt = now;
        ClosedByUserId = userId;

        var movement = NewMovement(CashRegisterMovementType.Closing, closingAmount, "Fechamento de caixa", userId, now);
        Movements.Add(movement);
        return movement;
    }

    /// <summary>Closing report: totals per payment method and expected versus counted cash.</summary>
    public CashRegisterSummary Summarize()
    {
        var expected = CashBalance;
        return new CashRegisterSummary(
            TotalSales: CompletedSales.Sum(s => s.TotalAmount),
            SaleCount: CompletedSales.Count(),
            TotalByCash: PaidWith(PaymentMethod.Cash),
            TotalByCard: PaidWith(PaymentMethod.CreditCard, PaymentMethod.DebitCard),
            TotalByPix: PaidWith(PaymentMethod.Pix),
            TotalWithdrawals: MovementTotal(CashRegisterMovementType.Withdrawal),
            TotalDeposits: MovementTotal(CashRegisterMovementType.Deposit),
            ExpectedCashBalance: expected,
            DeclaredClosingAmount: ClosingAmount,
            Difference: ClosingAmount - expected);
    }

    private void EnsureOpen(string message)
    {
        if (Status != CashRegisterStatus.Open)
            throw new BusinessException(message);
    }

    private CashRegisterMovement NewMovement(
        CashRegisterMovementType type, decimal amount, string? notes, Guid userId, DateTime now) => new()
        {
            Id = Guid.NewGuid(),
            SessionId = Id,
            CreatedByUserId = userId,
            Type = type,
            Amount = amount,
            Notes = notes,
            CreatedAt = now
        };
}

public record CashRegisterSummary(
    decimal TotalSales,
    int SaleCount,
    decimal TotalByCash,
    decimal TotalByCard,
    decimal TotalByPix,
    decimal TotalWithdrawals,
    decimal TotalDeposits,
    decimal ExpectedCashBalance,
    decimal? DeclaredClosingAmount,
    decimal? Difference);
