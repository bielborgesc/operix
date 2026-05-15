using Operix.Application.DTOs.Quotes;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Quotes;

public class ChangeQuoteStatusUseCase(
    IQuoteRepository repo,
    IServiceOrderRepository serviceOrderRepo,
    ICompanySettingsRepository settingsRepo)
{
    public async Task<QuoteResponse> ExecuteAsync(
        Guid companyId, Guid id, ChangeQuoteStatusRequest request, CancellationToken ct = default)
    {
        var quote = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Orçamento não encontrado.");

        if (quote.Status == QuoteStatus.Approved)
            throw new BusinessException("Orçamento aprovado não pode ser alterado.");

        ValidateTransition(quote.Status, request.Status);

        quote.Status = request.Status;
        quote.UpdatedAt = DateTime.UtcNow;

        await repo.UpdateAsync(quote, ct);

        if (request.Status == QuoteStatus.Approved)
        {
            var settings = await settingsRepo.GetByCompanyIdAsync(companyId, ct);
            if (settings?.QuoteAutoCreateOrder == true)
                await CreateServiceOrderFromQuote(quote, companyId, serviceOrderRepo, ct);
        }

        return GetQuotesUseCase.ToResponse(quote);
    }

    private static void ValidateTransition(QuoteStatus current, QuoteStatus next)
    {
        var valid = (current, next) switch
        {
            (QuoteStatus.Draft, QuoteStatus.Sent) => true,
            (QuoteStatus.Sent, QuoteStatus.Approved) => true,
            (QuoteStatus.Sent, QuoteStatus.Rejected) => true,
            _ => false
        };
        if (!valid)
            throw new BusinessException($"Transição de status inválida: {current} → {next}.");
    }

    private static async Task CreateServiceOrderFromQuote(
        Domain.Entities.Quote quote, Guid companyId,
        IServiceOrderRepository serviceOrderRepo, CancellationToken ct)
    {
        var count = await serviceOrderRepo.CountByCompanyAsync(companyId, ct);

        var subtotal = quote.Items.Sum(i => i.Subtotal);
        var discountValue = quote.DiscountType == DiscountType.Percentage
            ? subtotal * (quote.Discount / 100)
            : quote.Discount;
        var total = Math.Max(0, subtotal - discountValue);

        var serviceOrder = new ServiceOrder
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Number = $"OS-{(count + 1):D4}",
            ClientId = quote.ClientId,
            AssignedToId = quote.ResponsibleId,
            Description = quote.Description,
            InternalNotes = quote.InternalNotes,
            Status = ServiceOrderStatus.Open,
            TotalValue = total,
            QuoteId = quote.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Services = quote.Items.Where(i => i.Type == QuoteItemType.Service).Select(i => new ServiceOrderService
            {
                Id = Guid.NewGuid(),
                Name = i.Description,
                Price = i.Subtotal
            }).ToList(),
            Parts = quote.Items.Where(i => i.Type == QuoteItemType.Part).Select(i => new ServiceOrderPart
            {
                Id = Guid.NewGuid(),
                Description = i.Description,
                Value = i.Subtotal
            }).ToList(),
            StatusHistory = [new ServiceOrderStatusHistory
            {
                Id = Guid.NewGuid(),
                Status = ServiceOrderStatus.Open,
                ChangedById = quote.ResponsibleId,
                ChangedAt = DateTime.UtcNow
            }]
        };

        await serviceOrderRepo.AddAsync(serviceOrder, ct);
        quote.ServiceOrderId = serviceOrder.Id;
    }
}
