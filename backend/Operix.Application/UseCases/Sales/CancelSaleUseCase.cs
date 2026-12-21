using Operix.Application.Common;
using Operix.Application.DTOs.Sales;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Sales;

public class CancelSaleUseCase(
    ISaleRepository saleRepo,
    ICashRegisterRepository cashRegisterRepo,
    IFinancialEntryRepository financialEntryRepo,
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

            // RN-PDV-007: the receivable disappears with the sale; the stock is not returned.
            var entry = await financialEntryRepo.GetBySaleIdAsync(sale.Id, requester.CompanyId, ct);
            if (entry is not null)
                await financialEntryRepo.DeleteAsync(entry, ct);
            return sale.Id;
        }, ct);

        var saved = await saleRepo.GetByIdAsync(saleId, requester.CompanyId, ct)
            ?? throw new NotFoundException("Venda não encontrada.");
        return SaleMapper.ToResponse(saved);
    }
}
