using Operix.Domain.Common;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Domain.Entities;

public class ServiceOrder
{
    public const string ReceivableCategory = "Serviços";
    private const int DaysBetweenInstallments = 30;

    // Completed and Cancelled are final: once an order is closed its receivables exist,
    // so reopening it would duplicate or orphan financial entries.
    private static readonly Dictionary<ServiceOrderStatus, ServiceOrderStatus[]> AllowedTransitions = new()
    {
        [ServiceOrderStatus.Open] = [ServiceOrderStatus.InProgress, ServiceOrderStatus.Cancelled],
        [ServiceOrderStatus.InProgress] = [ServiceOrderStatus.WaitingParts, ServiceOrderStatus.Completed, ServiceOrderStatus.Cancelled],
        [ServiceOrderStatus.WaitingParts] = [ServiceOrderStatus.InProgress, ServiceOrderStatus.Cancelled],
        [ServiceOrderStatus.Completed] = [],
        [ServiceOrderStatus.Cancelled] = []
    };

    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Number { get; set; } = string.Empty;
    public Guid ClientId { get; set; }
    public Guid? AssignedToId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? InternalNotes { get; set; }
    public DateTime? ExpectedDate { get; set; }
    public DateTime? ClosedAt { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalValue { get; set; }
    public ServiceOrderStatus Status { get; set; } = ServiceOrderStatus.Open;
    public Guid? QuoteId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Company Company { get; set; } = null!;
    public Client Client { get; set; } = null!;
    public User? AssignedTo { get; set; }
    public ICollection<ServiceOrderService> Services { get; set; } = [];
    public ICollection<ServiceOrderPart> Parts { get; set; } = [];
    public ICollection<ServiceOrderStatusHistory> StatusHistory { get; set; } = [];

    public static string FormatNumber(int sequence) => $"OS-{sequence:D4}";

    public void ReplaceItems(IEnumerable<ServiceOrderService> services, IEnumerable<ServiceOrderPart> parts)
    {
        Services = services.ToList();
        Parts = parts.ToList();

        foreach (var service in Services) service.ServiceOrderId = Id;
        foreach (var part in Parts) part.ServiceOrderId = Id;

        RecalculateTotal();
    }

    /// <summary>A discount comes from the approved quote and survives later item edits.</summary>
    public void ApplyDiscount(decimal discountAmount)
    {
        Money.EnsureValidAmount(discountAmount, "Desconto");
        DiscountAmount = Money.Round(discountAmount);
        RecalculateTotal();
    }

    public void EnsureEditable()
    {
        if (Status is ServiceOrderStatus.Completed or ServiceOrderStatus.Cancelled)
            throw new BusinessException("Não é possível editar uma OS finalizada ou cancelada.");
    }

    public ServiceOrderStatusHistory ChangeStatus(ServiceOrderStatus next, Guid changedById, DateTime now)
    {
        if (!AllowedTransitions[Status].Contains(next))
            throw new BusinessException($"Transição de status inválida: {Status} → {next}.");

        Status = next;
        UpdatedAt = now;
        if (next == ServiceOrderStatus.Completed)
            ClosedAt = now;

        return RecordHistory(changedById, now);
    }

    public ServiceOrderStatusHistory RecordHistory(Guid changedById, DateTime now)
    {
        var history = new ServiceOrderStatusHistory
        {
            Id = Guid.NewGuid(),
            ServiceOrderId = Id,
            Status = Status,
            ChangedById = changedById,
            ChangedAt = now
        };
        StatusHistory.Add(history);
        return history;
    }

    /// <summary>
    /// Builds the receivables generated when the order is completed: one entry due today,
    /// or one per installment when the origin quote was sold in installments.
    /// </summary>
    public List<FinancialEntry> CreateReceivables(Quote? originQuote, DateTime now)
    {
        if (Status != ServiceOrderStatus.Completed)
            throw new InvalidOperationException("Receivables are created only for completed orders.");
        if (TotalValue <= 0)
            return [];

        var description = $"OS {Number} — {Client?.Name ?? "Cliente"}";
        var installmentCount = originQuote?.PaymentType == PaymentType.Installment
            ? originQuote.InstallmentCount ?? 1
            : 1;

        if (installmentCount < 2)
            return [NewReceivable(description, TotalValue, now.Date, originQuote?.Id, null, null, now)];

        var amounts = Money.Split(TotalValue, installmentCount);
        return amounts
            .Select((amount, index) =>
            {
                var number = index + 1;
                return NewReceivable(
                    $"{description} ({number}/{installmentCount})",
                    amount,
                    now.Date.AddDays(DaysBetweenInstallments * number),
                    originQuote!.Id, number, installmentCount, now);
            })
            .ToList();
    }

    private FinancialEntry NewReceivable(
        string description, decimal amount, DateTime dueDate, Guid? quoteId,
        int? installmentNumber, int? totalInstallments, DateTime now) => new()
        {
            Id = Guid.NewGuid(),
            CompanyId = CompanyId,
            Type = FinancialEntryType.Receivable,
            Description = description,
            ClientId = ClientId,
            Amount = amount,
            DueDate = dueDate,
            Category = ReceivableCategory,
            Status = FinancialEntryStatus.Open,
            Origin = FinancialEntryOrigin.ServiceOrder,
            ServiceOrderId = Id,
            QuoteId = quoteId,
            InstallmentNumber = installmentNumber,
            TotalInstallments = totalInstallments,
            CreatedAt = now
        };

    private void RecalculateTotal()
    {
        var itemsTotal = Services.Sum(s => s.Price) + Parts.Sum(p => p.Value);
        Money.EnsureValidAmount(itemsTotal, "Total da OS");
        TotalValue = Math.Max(0m, itemsTotal - DiscountAmount);
    }
}
