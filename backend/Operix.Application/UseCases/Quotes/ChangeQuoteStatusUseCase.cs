using Operix.Application.Common;
using Operix.Application.DTOs.Quotes;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Quotes;

public class ChangeQuoteStatusUseCase(
    IQuoteRepository repo,
    IServiceOrderRepository serviceOrderRepo,
    ICompanyRepository companyRepo,
    ICompanySettingsRepository settingsRepo,
    IUnitOfWork unitOfWork)
{
    public async Task<QuoteResponse> ExecuteAsync(
        CompanyRequester requester, Guid id, ChangeQuoteStatusRequest request, CancellationToken ct = default)
    {
        var quote = await repo.GetByIdAsync(id, requester.CompanyId, ct)
            ?? throw new NotFoundException("Orçamento não encontrado.");

        var previousStatus = quote.Status;
        var now = DateTime.UtcNow;
        quote.ChangeStatus(request.Status, now);

        var settings = await settingsRepo.GetByCompanyIdAsync(requester.CompanyId, ct);
        var createOrder = quote.Status == QuoteStatus.Approved && settings?.QuoteAutoCreateOrder == true;

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (createOrder)
            {
                var order = BuildServiceOrder(quote, requester.UserId, now);
                order.Number = ServiceOrder.FormatNumber(await companyRepo.NextServiceOrderNumberAsync(requester.CompanyId, ct));
                await serviceOrderRepo.AddAsync(order, ct);
                quote.ServiceOrderId = order.Id;
            }

            if (!await repo.TryUpdateStatusAsync(quote, previousStatus, ct))
                throw new ConflictException("O orçamento foi alterado por outra pessoa. Atualize a página e tente novamente.");

            return true;
        }, ct);

        return GetQuotesUseCase.ToResponse(quote);
    }

    private static ServiceOrder BuildServiceOrder(Quote quote, Guid approvedById, DateTime now)
    {
        var order = new ServiceOrder
        {
            Id = Guid.NewGuid(),
            CompanyId = quote.CompanyId,
            ClientId = quote.ClientId,
            AssignedToId = quote.ResponsibleId,
            Description = quote.Description,
            InternalNotes = quote.InternalNotes,
            Status = ServiceOrderStatus.Open,
            QuoteId = quote.Id,
            CreatedAt = now,
            UpdatedAt = now
        };
        order.ReplaceItems(
            quote.Items.Where(i => i.Type == QuoteItemType.Service).Select(i => ServiceOrderService.Create(i.Description, i.Subtotal)),
            quote.Items.Where(i => i.Type == QuoteItemType.Part).Select(i => ServiceOrderPart.Create(i.Description, i.Subtotal)));
        order.ApplyDiscount(quote.CalculateDiscountValue());
        order.RecordHistory(approvedById, now);
        return order;
    }
}
