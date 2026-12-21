using Operix.Domain.Common;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Domain.Entities;

/// <summary>
/// A point-of-sale sale. It is built in memory (items, discount, payments) and only becomes
/// Completed when the payments add up exactly to the total.
/// </summary>
public class Sale
{
    public const string ConsumerFinal = "Consumidor Final";
    public const string FinancialCategory = "Venda";

    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public string Number { get; set; } = string.Empty;
    public Guid? ClientId { get; set; }
    public Guid CashRegisterSessionId { get; set; }
    public Guid SoldByUserId { get; set; }
    /// <summary>Chosen by the client for each checkout attempt, so a repeated request returns the same sale.</summary>
    public Guid RequestId { get; set; }
    /// <summary>Fingerprint of the request that created the sale; a repeated RequestId must carry the same one.</summary>
    public string RequestHash { get; set; } = string.Empty;
    public decimal GrossAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public SaleStatus Status { get; set; } = SaleStatus.Open;
    public DateTime? ClosedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public Company Company { get; set; } = null!;
    public Client? Client { get; set; }
    public CashRegisterSession CashRegisterSession { get; set; } = null!;
    public User SoldByUser { get; set; } = null!;
    public ICollection<SaleItem> Items { get; set; } = [];
    public ICollection<SalePayment> Payments { get; set; } = [];

    // RN-PDV-010: "VD-0001", sequential per company and independent of orders and quotes.
    public static string FormatNumber(int sequence) => $"VD-{sequence:D4}";

    public static Sale Start(
        Guid companyId, Guid cashRegisterSessionId, Guid soldByUserId, Guid? clientId, Guid requestId, DateTime now) => new()
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            CashRegisterSessionId = cashRegisterSessionId,
            SoldByUserId = soldByUserId,
            ClientId = clientId,
            RequestId = requestId,
            Status = SaleStatus.Open,
            CreatedAt = now
        };

    /// <summary>Adds a line with a snapshot of the product name and price (RN-PDV-006).</summary>
    public void AddItem(ProductVariant variant, decimal quantity)
    {
        EnsureOpen();
        Quantity.EnsurePositive(quantity, "Quantidade");
        var alreadyInSale = Items.Where(i => i.ProductVariantId == variant.Id).Sum(i => i.Quantity);
        variant.EnsureCanSell(alreadyInSale + quantity);

        Items.Add(new SaleItem
        {
            Id = Guid.NewGuid(),
            SaleId = Id,
            ProductVariantId = variant.Id,
            ProductName = variant.Product.Name,
            VariantDescription = variant.AttributesDescription,
            Quantity = quantity,
            UnitPrice = variant.UnitPrice,
            Subtotal = Money.Round(quantity * variant.UnitPrice)
        });
        GrossAmount = Items.Sum(i => i.Subtotal);
        EnsureWithinMoneyLimit(GrossAmount);
        TotalAmount = GrossAmount - DiscountAmount;
    }

    // RN-PDV-009: the discount is an amount in reais over the whole sale, at most the gross amount.
    public void ApplyDiscount(decimal discount)
    {
        EnsureOpen();
        Money.EnsureValidAmount(discount, "Desconto");
        if (discount > GrossAmount)
            throw new BusinessException("Desconto não pode ser maior que o total.");

        DiscountAmount = discount;
        TotalAmount = GrossAmount - discount;
    }

    public void AddPayment(PaymentMethod method, decimal amount)
    {
        EnsureOpen();
        if (amount <= 0)
            throw new BusinessException("O valor de cada pagamento deve ser maior que zero.");
        Money.EnsureValidAmount(amount, "Valor do pagamento");

        Payments.Add(new SalePayment { Id = Guid.NewGuid(), SaleId = Id, Method = method, Amount = amount });
    }

    /// <summary>RN-PDV-003: there is at least one item and the payments match the total to the cent.</summary>
    public void EnsureReadyToComplete()
    {
        EnsureOpen();
        if (Items.Count == 0)
            throw new BusinessException("A venda deve ter pelo menos um item.");
        if (TotalAmount <= 0)
            throw new BusinessException("A venda precisa ter valor.");

        var paid = Payments.Sum(p => p.Amount);
        if (paid < TotalAmount)
            throw new BusinessException($"Faltam {Money.Format(TotalAmount - paid)} para fechar o total.");
        if (paid > TotalAmount)
            throw new BusinessException($"Os pagamentos passam do total em {Money.Format(paid - TotalAmount)}.");
    }

    public void Complete(string number, DateTime now)
    {
        EnsureReadyToComplete();
        Number = number;
        Status = SaleStatus.Completed;
        ClosedAt = now;
    }

    /// <summary>RN-PDV-004: one stock exit per item, linked to this sale.</summary>
    public List<StockMovement> CreateStockMovements(DateTime now) =>
        Items.Select(item => StockMovement.ForSaleItem(this, item, now)).ToList();

    /// <summary>The stock that comes back when the sale is cancelled, one entry per item.</summary>
    public List<StockMovement> CreateReturnMovements(Guid userId, DateTime now) =>
        Items.Select(item => StockMovement.ForSaleReturn(this, item, userId, now)).ToList();

    /// <summary>RN-PDV-005 and RN-PDV-011: the sale is paid on the spot, so its receivable is born paid.</summary>
    public FinancialEntry CreateReceivable(string? clientName, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        CompanyId = CompanyId,
        Type = FinancialEntryType.Receivable,
        Description = $"Venda {Number} — {clientName ?? ConsumerFinal}",
        ClientId = ClientId,
        Amount = TotalAmount,
        DueDate = now,
        PaidAt = now,
        Category = FinancialCategory,
        Status = FinancialEntryStatus.Paid,
        Origin = FinancialEntryOrigin.Sale,
        SaleId = Id,
        CreatedAt = now
    };

    /// <summary>
    /// RN-PDV-007 and RN-PDV-008: only a completed sale of the register that is still open can be
    /// cancelled. The stock comes back through <see cref="CreateReturnMovements"/>.
    /// </summary>
    public void Cancel(Guid? openSessionId)
    {
        if (Status != SaleStatus.Completed)
            throw new BusinessException("Somente vendas concluídas podem ser canceladas.");
        if (openSessionId != CashRegisterSessionId)
            throw new BusinessException("A venda só pode ser cancelada enquanto o caixa em que foi feita estiver aberto.");

        Status = SaleStatus.Cancelled;
    }

    private void EnsureOpen()
    {
        if (Status != SaleStatus.Open)
            throw new BusinessException("A venda já foi finalizada.");
    }

    private static void EnsureWithinMoneyLimit(decimal amount)
    {
        if (amount > Money.MaxAmount)
            throw new BusinessException("O total da venda excede o limite permitido.");
    }
}
