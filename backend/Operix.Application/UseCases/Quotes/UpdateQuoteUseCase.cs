using Operix.Application.DTOs.Quotes;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Quotes;

public class UpdateQuoteUseCase(IQuoteRepository repo, IUnitOfWork unitOfWork)
{
    public async Task<QuoteResponse> ExecuteAsync(
        Guid companyId, Guid id, UpdateQuoteRequest request, CancellationToken ct = default)
    {
        var quote = await repo.GetByIdAsync(id, companyId, ct)
            ?? throw new NotFoundException("Orçamento não encontrado.");

        quote.EnsureEditable();

        if (string.IsNullOrWhiteSpace(request.Description))
            throw new BusinessException("Descrição é obrigatória.");

        var now = DateTime.UtcNow;
        quote.Description = request.Description.Trim();
        quote.ClientNotes = request.ClientNotes?.Trim();
        quote.InternalNotes = request.InternalNotes?.Trim();
        quote.ReplaceItems(QuoteItemsMapper.ToItems(request.Items));
        quote.ApplyDiscount(request.Discount, request.DiscountType);
        quote.SetPaymentTerms(request.PaymentType, request.InstallmentCount);
        // An unchanged validity is kept even if it already passed, so old quotes stay editable.
        if (request.ValidUntil.Date != quote.ValidUntil.Date)
            quote.SetValidUntil(request.ValidUntil, now);
        quote.UpdatedAt = now;

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await repo.UpdateAsync(quote, ct);
            return true;
        }, ct);

        var saved = await repo.GetByIdAsync(quote.Id, companyId, ct) ?? quote;
        return GetQuotesUseCase.ToResponse(saved);
    }
}
