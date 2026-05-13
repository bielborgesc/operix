using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;

namespace Operix.Application.UseCases.Sales;

public class GetSalesUseCase(ISaleRepository saleRepo)
{
    public async Task<object> ExecuteAsync(
        Guid companyId, int page, int pageSize, string? search,
        SaleStatus? status, Guid? sessionId, CancellationToken ct = default)
    {
        var (items, total) = await saleRepo.GetPagedAsync(companyId, page, pageSize, search, status, sessionId, ct);

        var responses = items.Select(s => new SaleResponse
        {
            Id = s.Id,
            CompanyId = s.CompanyId,
            Number = s.Number,
            ClientId = s.ClientId,
            ClientName = s.Client?.Name,
            CashRegisterSessionId = s.CashRegisterSessionId,
            SoldByUserId = s.SoldByUserId,
            GrossAmount = s.GrossAmount,
            DiscountAmount = s.DiscountAmount,
            TotalAmount = s.TotalAmount,
            Status = s.Status.ToString(),
            ClosedAt = s.ClosedAt,
            CreatedAt = s.CreatedAt,
            Items = s.Items.Select(i => new SaleItemResponse
            {
                Id = i.Id,
                ProductVariantId = i.ProductVariantId,
                ProductName = i.ProductName,
                VariantDescription = i.VariantDescription,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                Subtotal = i.Subtotal
            }).ToList(),
            Payments = s.Payments.Select(p => new SalePaymentResponse
            {
                Id = p.Id,
                Method = p.Method.ToString(),
                Amount = p.Amount
            }).ToList()
        }).ToList();

        return new
        {
            Items = responses,
            TotalCount = total,
            Page = page,
            PageSize = pageSize,
            TotalPages = (int)Math.Ceiling((double)total / pageSize)
        };
    }
}
