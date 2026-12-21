using Operix.Application.Common;
using Operix.Application.DTOs.Sales;
using Operix.Domain.Entities;

namespace Operix.Application.UseCases.Sales;

internal static class SaleMapper
{
    public static SaleResponse ToResponse(Sale sale) => new()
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

    /// <summary>
    /// Technicians open, sell and close, but do not see the register's movements and totals
    /// (decision D2 of 2026-12-21): for them the session is only a confirmation.
    /// </summary>
    public static CashRegisterSessionResponse ToResponse(CashRegisterSession session, CompanyRequester requester)
    {
        var includeTotals = !requester.IsTechnician;
        var summary = session.Summarize();
        return new CashRegisterSessionResponse
        {
            Id = session.Id,
            CompanyId = session.CompanyId,
            OpenedByUserId = session.OpenedByUserId,
            ClosedByUserId = session.ClosedByUserId,
            OpeningAmount = session.OpeningAmount,
            ClosingAmount = session.ClosingAmount,
            Status = session.Status.ToString(),
            OpenedAt = session.OpenedAt,
            ClosedAt = session.ClosedAt,
            Movements = includeTotals ? session.Movements.OrderBy(m => m.CreatedAt).Select(ToResponse).ToList() : [],
            TotalSales = includeTotals ? summary.TotalSales : null,
            SaleCount = includeTotals ? summary.SaleCount : null
        };
    }

    public static CashRegisterMovementResponse ToResponse(CashRegisterMovement movement) => new()
    {
        Id = movement.Id,
        Type = movement.Type.ToString(),
        Amount = movement.Amount,
        Notes = movement.Notes,
        CreatedAt = movement.CreatedAt
    };
}
