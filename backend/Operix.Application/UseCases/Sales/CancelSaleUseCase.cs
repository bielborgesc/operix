using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

public class CancelSaleUseCase(
    ISaleRepository saleRepo,
    ICashRegisterRepository cashRegisterRepo,
    IFinancialEntryRepository financialEntryRepo,
    IUnitOfWork uow)
{
    public async Task<SaleResponse> ExecuteAsync(
        Guid companyId, Guid saleId, CancellationToken ct = default)
    {
        var sale = await saleRepo.GetByIdAsync(saleId, companyId, ct)
            ?? throw new NotFoundException("Venda não encontrada.");

        if (sale.Status != SaleStatus.Completed)
            throw new BusinessException("Somente vendas concluídas podem ser canceladas.");

        // Verify the cash register session is still open
        var session = await cashRegisterRepo.GetByIdAsync(sale.CashRegisterSessionId, companyId, ct);
        if (session is null || session.Status != CashRegisterStatus.Open)
            throw new BusinessException("Não é possível cancelar uma venda de um caixa já fechado.");

        // Cancel the sale and remove the linked FinancialEntry atomically:
        // the entry must never disappear while the sale stays Completed (RN-PDV-007)
        await uow.BeginTransactionAsync(ct);
        try
        {
            sale.Status = SaleStatus.Cancelled;

            var entry = await financialEntryRepo.GetBySaleIdAsync(sale.Id, ct);
            if (entry != null)
                await financialEntryRepo.DeleteAsync(entry, ct);

            await saleRepo.UpdateAsync(sale, ct);
            await uow.CommitTransactionAsync(ct);
        }
        catch
        {
            await uow.RollbackTransactionAsync(ct);
            throw;
        }

        return new SaleResponse
        {
            Id = sale.Id,
            CompanyId = sale.CompanyId,
            Number = sale.Number,
            ClientId = sale.ClientId,
            ClientName = sale.Client?.Name,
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
}
