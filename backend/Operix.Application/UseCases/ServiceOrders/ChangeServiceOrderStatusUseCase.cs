using Operix.Application.Common;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.ServiceOrders;

public class ChangeServiceOrderStatusUseCase(
    IServiceOrderRepository repo,
    IFinancialEntryRepository financialRepo,
    IQuoteRepository quoteRepo,
    IUnitOfWork unitOfWork)
{
    public async Task<ServiceOrderResponse> ExecuteAsync(
        CompanyRequester requester, Guid id, ChangeStatusRequest request, CancellationToken ct = default)
    {
        var order = await ServiceOrderAssignee.GetVisibleOrderAsync(requester, id, repo, ct);

        var previousStatus = order.Status;
        var now = DateTime.UtcNow;
        var history = order.ChangeStatus(request.Status, requester.UserId, now);

        var originQuote = request.Status == ServiceOrderStatus.Completed && order.QuoteId.HasValue
            ? await quoteRepo.GetByIdAsync(order.QuoteId.Value, requester.CompanyId, ct)
            : null;

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // The conditional update makes a double click or two users completing the order at once
            // fail here, before any receivable is created twice.
            if (!await repo.TryUpdateStatusAsync(order, previousStatus, history, ct))
                throw new ConflictException("A OS foi alterada por outra pessoa. Atualize a página e tente novamente.");

            if (order.Status == ServiceOrderStatus.Completed)
                await financialRepo.AddRangeAsync(order.CreateReceivables(originQuote, now), ct);

            return true;
        }, ct);

        var saved = await repo.GetByIdAsync(order.Id, requester.CompanyId, ct) ?? order;
        return GetServiceOrdersUseCase.ToResponse(saved);
    }
}
