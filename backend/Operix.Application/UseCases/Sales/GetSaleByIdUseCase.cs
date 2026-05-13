using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

public class GetSaleByIdUseCase(ISaleRepository saleRepo)
{
    public async Task<SaleResponse> ExecuteAsync(
        Guid companyId, Guid saleId, CancellationToken ct = default)
    {
        var sale = await saleRepo.GetByIdAsync(saleId, companyId, ct)
            ?? throw new NotFoundException("Venda não encontrada.");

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
