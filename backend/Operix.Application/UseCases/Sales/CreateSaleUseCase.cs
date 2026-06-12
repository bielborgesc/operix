using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

public class CreateSaleUseCase(
    ICashRegisterRepository cashRegisterRepo,
    ISaleRepository saleRepo,
    IProductVariantRepository variantRepo,
    IClientRepository clientRepo,
    IUnitOfWork uow)
{
    public async Task<SaleResponse> ExecuteAsync(
        Guid companyId, Guid userId, CreateSaleRequest request, CancellationToken ct = default)
    {
        // 1. Ensure there is an open cash register session
        var session = await cashRegisterRepo.GetOpenSessionAsync(companyId, ct)
            ?? throw new BusinessException("Não há caixa aberto. Abra o caixa antes de realizar uma venda.");

        if (request.Items == null || request.Items.Count == 0)
            throw new BusinessException("A venda deve ter pelo menos um item.");

        if (request.Payments == null || request.Payments.Count == 0)
            throw new BusinessException("A venda deve ter pelo menos um pagamento.");

        await uow.BeginTransactionAsync(ct);

        try
        {
            // 2. Fetch variants, validate and build items (all tracked by EF)
            var saleItems = new List<SaleItem>();
            var stockMovements = new List<StockMovement>();

            foreach (var itemReq in request.Items)
            {
                if (itemReq.Quantity < 0.001m)
                    throw new BusinessException("Quantidade mínima por item é 0.001.");

                // GetTrackedAsync returns an EF-tracked entity; stock change will be picked up by SaveChanges
                var variant = await variantRepo.GetTrackedAsync(itemReq.ProductVariantId, companyId, ct)
                    ?? throw new NotFoundException($"Variante {itemReq.ProductVariantId} não encontrada.");

                if (!variant.IsActive)
                    throw new BusinessException($"A variante '{variant.Product.Name}' está inativa e não pode ser vendida.");

                if (variant.StockQuantity < itemReq.Quantity)
                    throw new BusinessException(
                        $"Estoque insuficiente para '{variant.Product.Name}'. Disponível: {variant.StockQuantity}.");

                // Atomic conditional decrement: protects against a concurrent sale taking
                // the same stock between the check above and the commit (RN-EST-002 race)
                var decremented = await variantRepo.TryDecrementStockAsync(variant.Id, itemReq.Quantity, ct);
                if (!decremented)
                    throw new BusinessException(
                        $"Estoque insuficiente para '{variant.Product.Name}' — outra venda consumiu o estoque disponível.");

                // Snapshot price: PriceOverride if set, otherwise parent BasePrice
                var unitPrice = variant.PriceOverride ?? variant.Product.BasePrice;

                // Build variant description snapshot from attribute values
                var variantDesc = variant.AttributeValues.Count > 0
                    ? string.Join(", ", variant.AttributeValues
                        .Select(av => $"{av.AttributeValue.Attribute.Name}: {av.AttributeValue.Value}"))
                    : null;

                saleItems.Add(new SaleItem
                {
                    Id = Guid.NewGuid(),
                    ProductVariantId = variant.Id,
                    ProductName = variant.Product.Name,
                    VariantDescription = variantDesc,
                    Quantity = itemReq.Quantity,
                    UnitPrice = unitPrice,
                    Subtotal = itemReq.Quantity * unitPrice
                });

                // Keep the tracked entity in sync with the database value written above.
                // EF persists this absolute value at SaveChanges while the row lock from
                // the conditional UPDATE is still held, so no concurrent write is lost.
                variant.StockQuantity -= itemReq.Quantity;

                stockMovements.Add(new StockMovement
                {
                    Id = Guid.NewGuid(),
                    CompanyId = companyId,
                    ProductVariantId = variant.Id,
                    Type = StockMovementType.Out,
                    Quantity = itemReq.Quantity,
                    Reason = "Venda",
                    CreatedByUserId = userId,
                    CreatedAt = DateTime.UtcNow
                });
            }

            // 3. Calculate amounts
            var grossAmount = saleItems.Sum(i => i.Subtotal);
            if (request.DiscountAmount < 0)
                throw new BusinessException("O desconto não pode ser negativo.");
            if (request.DiscountAmount > grossAmount)
                throw new BusinessException("O desconto não pode ser maior que o valor bruto da venda.");
            var totalAmount = grossAmount - request.DiscountAmount;

            // 4. Build and validate payments
            var salePayments = new List<SalePayment>();
            foreach (var payReq in request.Payments)
            {
                if (!Enum.TryParse<PaymentMethod>(payReq.Method, true, out var method))
                    throw new BusinessException($"Método de pagamento inválido: '{payReq.Method}'.");
                if (payReq.Amount <= 0)
                    throw new BusinessException("O valor de cada pagamento deve ser maior que zero.");
                salePayments.Add(new SalePayment
                {
                    Id = Guid.NewGuid(),
                    Method = method,
                    Amount = payReq.Amount
                });
            }

            var paymentsTotal = salePayments.Sum(p => p.Amount);
            if (Math.Abs(paymentsTotal - totalAmount) > 0.01m)
                throw new BusinessException(
                    $"A soma dos pagamentos (R$ {paymentsTotal:F2}) deve ser igual ao total da venda (R$ {totalAmount:F2}).");

            // 5. Generate sequential number
            var saleNumber = await saleRepo.GetNextNumberAsync(companyId, ct);

            // 6. Resolve client name for financial entry description
            string? clientName = null;
            if (request.ClientId.HasValue)
            {
                var client = await clientRepo.GetByIdAsync(request.ClientId.Value, companyId, ct);
                clientName = client?.Name;
            }

            var now = DateTime.UtcNow;

            // 7. Build Sale aggregate
            var sale = new Sale
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                Number = saleNumber,
                ClientId = request.ClientId,
                CashRegisterSessionId = session.Id,
                SoldByUserId = userId,
                GrossAmount = grossAmount,
                DiscountAmount = request.DiscountAmount,
                TotalAmount = totalAmount,
                Status = SaleStatus.Completed,
                ClosedAt = now,
                CreatedAt = now
            };

            foreach (var item in saleItems)
            {
                item.SaleId = sale.Id;
                sale.Items.Add(item);
            }
            foreach (var payment in salePayments)
            {
                payment.SaleId = sale.Id;
                sale.Payments.Add(payment);
            }

            foreach (var mv in stockMovements)
                mv.SourceSaleId = sale.Id;

            // 8. Build FinancialEntry (Receivable, already Paid, Origin=Sale)
            var financialEntry = new FinancialEntry
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                Type = FinancialEntryType.Receivable,
                Description = $"Venda {saleNumber} — {clientName ?? "Consumidor Final"}",
                ClientId = request.ClientId,
                Amount = totalAmount,
                DueDate = now,
                PaidAt = now,
                Category = "Venda",
                Status = FinancialEntryStatus.Paid,
                Origin = FinancialEntryOrigin.Sale,
                SaleId = sale.Id,
                CreatedAt = now
            };

            // 9. Stage all entities and persist atomically in one SaveChanges
            uow.Add(sale);
            foreach (var mv in stockMovements)
                uow.Add(mv);
            uow.Add(financialEntry);

            await uow.SaveChangesAsync(ct);
            await uow.CommitTransactionAsync(ct);

            return MapToResponse(sale, clientName);
        }
        catch
        {
            await uow.RollbackTransactionAsync(ct);
            throw;
        }
    }

    private static SaleResponse MapToResponse(Sale sale, string? clientName) => new()
    {
        Id = sale.Id,
        CompanyId = sale.CompanyId,
        Number = sale.Number,
        ClientId = sale.ClientId,
        ClientName = clientName,
        CashRegisterSessionId = sale.CashRegisterSessionId,
        SoldByUserId = sale.SoldByUserId,
        GrossAmount = sale.GrossAmount,
        DiscountAmount = sale.DiscountAmount,
        TotalAmount = sale.TotalAmount,
        Status = sale.Status.ToString(),
        ClosedAt = sale.ClosedAt,
        CreatedAt = sale.CreatedAt,
        Items = sale.Items.Select(i => new SaleItemResponse
        {
            Id = i.Id,
            ProductVariantId = i.ProductVariantId,
            ProductName = i.ProductName,
            VariantDescription = i.VariantDescription,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            Subtotal = i.Subtotal
        }).ToList(),
        Payments = sale.Payments.Select(p => new SalePaymentResponse
        {
            Id = p.Id,
            Method = p.Method.ToString(),
            Amount = p.Amount
        }).ToList()
    };
}
