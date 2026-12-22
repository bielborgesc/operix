using Operix.Application.Common;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

/// <summary>
/// Cancels a sale of the open register: the stock comes back with one movement per item and the
/// receivable is kept, marked Cancelled, all in one transaction (RN-PDV-007, decision D1 of 2026-12-21).
/// </summary>
public class CancelSaleUseCase(
    ISaleRepository saleRepo,
    ICashRegisterRepository cashRegisterRepo,
    IFinancialEntryRepository financialEntryRepo,
    IProductVariantRepository variantRepo,
    IStockMovementRepository movementRepo,
    IUnitOfWork unitOfWork)
{
    public async Task<SaleResponse> ExecuteAsync(CompanyRequester requester, Guid saleId, CancellationToken ct = default)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Locked first: the register cannot close while the cancellation is being saved.
            var openSessionId = await cashRegisterRepo.LockOpenSessionAsync(requester.CompanyId, ct);
            var sale = await SaleAccess.GetVisibleAsync(saleRepo, requester, saleId, ct);

            sale.Cancel(openSessionId);
            if (!await saleRepo.TrySaveCancellationAsync(sale, ct))
                throw new ConflictException("A venda já foi cancelada.");

            var now = DateTime.UtcNow;
            foreach (var item in sale.Items)
                await variantRepo.TryChangeStockAsync(item.ProductVariantId, sale.CompanyId, item.Quantity, ct);
            await movementRepo.AddRangeAsync(sale.CreateReturnMovements(requester.UserId, now), ct);

            var entry = await financialEntryRepo.GetBySaleIdAsync(sale.Id, requester.CompanyId, ct);
            if (entry is not null)
            {
                entry.CancelSaleReceivable(sale.Number, BrazilTime.FromUtc(now));
                await financialEntryRepo.UpdateAsync(entry, ct);
            }
            return sale.Id;
        }, ct);

        var saved = await saleRepo.GetByIdAsync(saleId, requester.CompanyId, ct)
            ?? throw new NotFoundException("Venda não encontrada.");
        return SaleMapper.ToResponse(saved);
    }
}
