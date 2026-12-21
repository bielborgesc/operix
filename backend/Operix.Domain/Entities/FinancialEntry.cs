using System.Globalization;
using Operix.Domain.Common;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Domain.Entities;

public class FinancialEntry
{
    private const int DaysToPayRemainder = 30;
    private const string RemainderSuffix = " (saldo)";

    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public FinancialEntryType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid? ClientId { get; set; }
    public string? SupplierName { get; set; }
    public decimal Amount { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? PaidAt { get; set; }
    public string Category { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public FinancialEntryStatus Status { get; set; } = FinancialEntryStatus.Open;
    public FinancialEntryOrigin Origin { get; set; } = FinancialEntryOrigin.Manual;
    public decimal? PaidAmount { get; set; }
    public Guid? ParentEntryId { get; set; }
    public int? InstallmentNumber { get; set; }
    public int? TotalInstallments { get; set; }
    public Guid? ServiceOrderId { get; set; }
    public Guid? QuoteId { get; set; }
    public Guid? SaleId { get; set; }
    public DateTime CreatedAt { get; set; }

    public Company Company { get; set; } = null!;
    public Client? Client { get; set; }

    /// <summary>
    /// A partially paid entry is closed: its unpaid balance lives in a new "remainder" entry,
    /// so it can no longer be paid, edited or deleted.
    /// </summary>
    public bool IsSettled => Status is FinancialEntryStatus.Paid or FinancialEntryStatus.PartiallyPaid;

    /// <summary>How much money actually changed hands for this entry.</summary>
    public decimal SettledAmount => Status switch
    {
        FinancialEntryStatus.Paid => Amount,
        FinancialEntryStatus.PartiallyPaid => PaidAmount ?? 0m,
        _ => 0m
    };

    // Dates outside this range are typing mistakes (a year with a missing digit, for example).
    private static readonly DateTime EarliestDueDate = new(2000, 1, 1);
    private const int MaxYearsAhead = 10;

    public static void EnsureValidDueDate(DateTime dueDate, DateTime today)
    {
        if (dueDate.Date < EarliestDueDate || dueDate.Date > today.Date.AddYears(MaxYearsAhead))
            throw new BusinessException($"Vencimento deve ficar entre {EarliestDueDate:dd/MM/yyyy} e {MaxYearsAhead} anos à frente.");
    }

    public static FinancialEntryStatus StatusForDueDate(DateTime dueDate, DateTime today) =>
        dueDate.Date < today.Date ? FinancialEntryStatus.Overdue : FinancialEntryStatus.Open;

    public void EnsureEditable()
    {
        if (Status == FinancialEntryStatus.Cancelled)
            throw new BusinessException("Lançamento cancelado não pode ser alterado.");
        if (IsSettled)
            throw new BusinessException("Lançamento pago ou parcialmente pago não pode ser alterado.");
    }

    /// <summary>
    /// The sale was cancelled: the receivable stays, marked Cancelled, so the history still shows
    /// that the money came in and went back (RN-PDV-007).
    /// </summary>
    /// <param name="cancelledAtLocal">The moment in the time people read (the receipt and the screens), not UTC.</param>
    public void CancelSaleReceivable(string saleNumber, DateTime cancelledAtLocal)
    {
        Status = FinancialEntryStatus.Cancelled;
        var note = $"Venda {saleNumber} cancelada em {cancelledAtLocal.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)}.";
        Notes = string.IsNullOrWhiteSpace(Notes) ? note : $"{Notes}\n{note}";
    }

    /// <summary>
    /// Pays the entry. Without an amount (or with the full amount) the entry is paid in full;
    /// with a smaller amount it becomes partially paid and the returned entry carries the balance.
    /// </summary>
    public FinancialEntry? Pay(decimal? amount, DateTime now)
    {
        if (Status == FinancialEntryStatus.Cancelled)
            throw new BusinessException("Lançamento cancelado não pode ser pago.");
        if (IsSettled)
            throw new BusinessException("Lançamento já está pago.");

        var paidAmount = amount ?? Amount;
        if (paidAmount <= 0)
            throw new BusinessException("O valor pago deve ser maior que zero.");
        Money.EnsureValidAmount(paidAmount, "Valor pago");
        if (paidAmount > Amount)
            throw new BusinessException("O valor pago não pode ser maior que o saldo do lançamento.");

        PaidAt = now;
        if (paidAmount == Amount)
        {
            Status = FinancialEntryStatus.Paid;
            return null;
        }

        Status = FinancialEntryStatus.PartiallyPaid;
        PaidAmount = paidAmount;
        return CreateRemainder(Amount - paidAmount, now);
    }

    private FinancialEntry CreateRemainder(decimal balance, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        CompanyId = CompanyId,
        Type = Type,
        Description = Description.EndsWith(RemainderSuffix) ? Description : Description + RemainderSuffix,
        ClientId = ClientId,
        SupplierName = SupplierName,
        Amount = balance,
        DueDate = DueDate.AddDays(DaysToPayRemainder),
        Category = Category,
        Notes = Notes,
        Status = StatusForDueDate(DueDate.AddDays(DaysToPayRemainder), now),
        Origin = Origin,
        ServiceOrderId = ServiceOrderId,
        QuoteId = QuoteId,
        ParentEntryId = ParentEntryId ?? Id,
        InstallmentNumber = InstallmentNumber,
        TotalInstallments = TotalInstallments,
        CreatedAt = now
    };
}
