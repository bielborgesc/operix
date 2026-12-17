using Operix.Domain.Common;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Domain.Entities;

public class Quote
{
    public const int DefaultInstallmentCount = 2;
    public const int MaxInstallmentCount = 12;

    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Number { get; set; } = string.Empty;
    public Guid ClientId { get; set; }
    public Guid ResponsibleId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ClientNotes { get; set; }
    public string? InternalNotes { get; set; }
    public decimal Discount { get; set; }
    public DiscountType DiscountType { get; set; }
    public DateTime ValidUntil { get; set; }
    public QuoteStatus Status { get; set; } = QuoteStatus.Draft;
    public PaymentType PaymentType { get; set; } = PaymentType.Cash;
    public int? InstallmentCount { get; set; }
    public Guid? ServiceOrderId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Company Company { get; set; } = null!;
    public Client Client { get; set; } = null!;
    public User Responsible { get; set; } = null!;
    public ICollection<QuoteItem> Items { get; set; } = [];

    public static string FormatNumber(int sequence) => $"ORC-{sequence:D4}";

    public decimal CalculateSubtotal() => Items.Sum(i => i.Subtotal);

    public decimal CalculateDiscountValue()
    {
        var subtotal = CalculateSubtotal();
        return DiscountType == DiscountType.Percentage
            ? Money.Round(subtotal * Discount / 100m)
            : Discount;
    }

    public decimal CalculateTotal() => Math.Max(0m, CalculateSubtotal() - CalculateDiscountValue());

    public void ReplaceItems(IEnumerable<QuoteItem> items)
    {
        var newItems = items.ToList();
        if (newItems.Count == 0)
            throw new BusinessException("O orçamento precisa de ao menos um item.");

        foreach (var item in newItems)
            item.QuoteId = Id;

        Items = newItems;
        Money.EnsureValidAmount(CalculateSubtotal(), "Subtotal do orçamento");
    }

    /// <summary>Must be called after <see cref="ReplaceItems"/>, because the limit depends on the subtotal.</summary>
    public void ApplyDiscount(decimal discount, DiscountType discountType)
    {
        if (discount < 0)
            throw new BusinessException("Desconto não pode ser negativo.");
        if (discountType == DiscountType.Percentage && discount > 100)
            throw new BusinessException("Desconto percentual não pode passar de 100%.");

        Discount = discountType == DiscountType.Fixed ? Money.Round(discount) : discount;
        DiscountType = discountType;

        if (CalculateDiscountValue() > CalculateSubtotal())
            throw new BusinessException("Desconto não pode ser maior que o subtotal dos itens.");
    }

    public void SetPaymentTerms(PaymentType paymentType, int? installmentCount)
    {
        PaymentType = paymentType;

        if (paymentType != PaymentType.Installment)
        {
            InstallmentCount = null;
            return;
        }

        var count = installmentCount ?? DefaultInstallmentCount;
        if (count < 1 || count > MaxInstallmentCount)
            throw new BusinessException($"O parcelamento deve ter de 1 a {MaxInstallmentCount} parcelas.");
        InstallmentCount = count;
    }

    public void SetValidUntil(DateTime validUntil, DateTime today)
    {
        if (validUntil.Date < today.Date)
            throw new BusinessException("A validade do orçamento não pode estar no passado.");
        ValidUntil = validUntil.Date;
    }

    public void EnsureEditable()
    {
        if (Status != QuoteStatus.Draft && Status != QuoteStatus.Sent)
            throw new BusinessException("Orçamento só pode ser editado em status Rascunho ou Enviado.");
    }

    public void ChangeStatus(QuoteStatus next, DateTime now)
    {
        var allowed = (Status, next) switch
        {
            (QuoteStatus.Draft, QuoteStatus.Sent) => true,
            (QuoteStatus.Sent, QuoteStatus.Approved) => true,
            (QuoteStatus.Sent, QuoteStatus.Rejected) => true,
            _ => false
        };
        if (!allowed)
            throw new BusinessException($"Transição de status inválida: {Status} → {next}.");
        if (next == QuoteStatus.Approved && ValidUntil.Date < now.Date)
            throw new BusinessException("Orçamento vencido não pode ser aprovado. Atualize a validade antes.");

        Status = next;
        UpdatedAt = now;
    }
}
