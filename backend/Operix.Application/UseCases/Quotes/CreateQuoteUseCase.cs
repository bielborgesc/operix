using Operix.Application.Common;
using Operix.Application.DTOs.Quotes;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Quotes;

public class CreateQuoteUseCase(
    IQuoteRepository repo,
    IClientRepository clientRepo,
    ICompanyRepository companyRepo,
    ICompanySettingsRepository settingsRepo,
    IUnitOfWork unitOfWork)
{
    public async Task<QuoteResponse> ExecuteAsync(
        CompanyRequester requester, CreateQuoteRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new BusinessException("Descrição é obrigatória.");

        _ = await clientRepo.GetByIdAsync(request.ClientId, requester.CompanyId, ct)
            ?? throw new NotFoundException("Cliente não encontrado.");

        var settings = await settingsRepo.GetByCompanyIdAsync(requester.CompanyId, ct) ?? new CompanySettings();
        var now = DateTime.UtcNow;

        var quote = new Quote
        {
            Id = Guid.NewGuid(),
            CompanyId = requester.CompanyId,
            ClientId = request.ClientId,
            ResponsibleId = requester.UserId,
            Description = request.Description.Trim(),
            ClientNotes = request.ClientNotes?.Trim() ?? settings.QuoteDefaultClientNotes,
            InternalNotes = request.InternalNotes?.Trim(),
            Status = QuoteStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now
        };
        quote.ReplaceItems(QuoteItemsMapper.ToItems(request.Items));
        quote.ApplyDiscount(request.Discount, request.DiscountType);
        quote.SetPaymentTerms(request.PaymentType, request.InstallmentCount);
        quote.SetValidUntil(request.ValidUntil ?? now.Date.AddDays(settings.QuoteDefaultValidityDays), now);

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            quote.Number = Quote.FormatNumber(await companyRepo.NextQuoteNumberAsync(requester.CompanyId, ct));
            await repo.AddAsync(quote, ct);
            return quote.Id;
        }, ct);

        var saved = await repo.GetByIdAsync(quote.Id, requester.CompanyId, ct) ?? quote;
        return GetQuotesUseCase.ToResponse(saved);
    }
}
