using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.ServiceOrders;

public class ChangeServiceOrderStatusUseCase(
    IServiceOrderRepository repo,
    ICompanyMemberRepository memberRepo,
    IFinancialEntryRepository financialRepo,
    IQuoteRepository quoteRepo)
{
    public async Task<ServiceOrderResponse> ExecuteAsync(
        Guid companyId, Guid id, Guid requestingUserId, ChangeStatusRequest request, CancellationToken ct = default)
    {
        var order = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Ordem de serviço não encontrada.");

        if (order.Status == ServiceOrderStatus.Cancelled)
            throw new BusinessException("OS cancelada não pode ser reaberta.");

        var member = await memberRepo.GetByUserAndCompanyAsync(requestingUserId, companyId, ct);
        if (member?.Role == CompanyRole.Technician && order.AssignedToId != requestingUserId)
            throw new ForbiddenException("Técnico só pode alterar status de OS atribuídas a ele.");

        var previousStatus = order.Status;
        order.Status = request.Status;
        order.UpdatedAt = DateTime.UtcNow;

        if (request.Status == ServiceOrderStatus.Completed)
            order.ClosedAt = DateTime.UtcNow;

        var history = new ServiceOrderStatusHistory
        {
            Id = Guid.NewGuid(),
            ServiceOrderId = order.Id,
            Status = request.Status,
            ChangedById = requestingUserId,
            ChangedAt = DateTime.UtcNow
        };

        await repo.UpdateStatusAsync(order.Id, order.Status, order.UpdatedAt, order.ClosedAt, history, ct);

        if (request.Status == ServiceOrderStatus.Completed && order.TotalValue > 0)
        {
            // Check if the order originated from a quote with installment payment
            Domain.Entities.Quote? originQuote = null;
            if (order.QuoteId.HasValue)
                originQuote = await quoteRepo.GetByIdAsync(order.QuoteId.Value, companyId, ct);

            var baseDescription = $"OS {order.Number} — {order.Client?.Name ?? "Cliente"}";

            if (originQuote?.PaymentType == PaymentType.Installment &&
                originQuote.InstallmentCount is >= 2)
            {
                var n = originQuote.InstallmentCount.Value;
                var installmentAmount = Math.Round(order.TotalValue / n, 2);
                var now = DateTime.UtcNow;

                for (int i = 1; i <= n; i++)
                {
                    await financialRepo.AddAsync(new FinancialEntry
                    {
                        Id = Guid.NewGuid(),
                        CompanyId = companyId,
                        Type = FinancialEntryType.Receivable,
                        Description = $"{baseDescription} ({i}/{n})",
                        ClientId = order.ClientId,
                        Amount = installmentAmount,
                        DueDate = now.Date.AddDays(30 * i),
                        Category = "Serviços",
                        Status = FinancialEntryStatus.Open,
                        Origin = FinancialEntryOrigin.ServiceOrder,
                        ServiceOrderId = order.Id,
                        QuoteId = originQuote.Id,
                        InstallmentNumber = i,
                        TotalInstallments = n,
                        CreatedAt = now
                    }, ct);
                }
            }
            else
            {
                await financialRepo.AddAsync(new FinancialEntry
                {
                    Id = Guid.NewGuid(),
                    CompanyId = companyId,
                    Type = FinancialEntryType.Receivable,
                    Description = baseDescription,
                    ClientId = order.ClientId,
                    Amount = order.TotalValue,
                    DueDate = DateTime.UtcNow.Date,
                    Category = "Serviços",
                    Status = FinancialEntryStatus.Open,
                    Origin = FinancialEntryOrigin.ServiceOrder,
                    ServiceOrderId = order.Id,
                    QuoteId = originQuote?.Id,
                    CreatedAt = DateTime.UtcNow
                }, ct);
            }
        }

        return GetServiceOrdersUseCase.ToResponse(order);
    }
}
