using Operix.Application.DTOs.Quotes;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Quotes;

public class CreateQuoteUseCase(
    IQuoteRepository repo,
    IClientRepository clientRepo,
    ICompanySettingsRepository settingsRepo)
{
    public async Task<QuoteResponse> ExecuteAsync(
        Guid companyId, Guid responsibleId, CreateQuoteRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new BusinessException("Descrição é obrigatória.");

        var client = await clientRepo.GetByIdAsync(request.ClientId, companyId, ct)
            ?? throw new NotFoundException("Cliente não encontrado.");

        var settings = await settingsRepo.GetByCompanyIdAsync(companyId, ct);
        var validityDays = settings?.QuoteDefaultValidityDays ?? 7;

        var subtotal = request.Items?.Sum(i => i.Quantity * i.UnitPrice) ?? 0;
        if (request.Discount > 0)
        {
            var discountValue = request.DiscountType == DiscountType.Percentage
                ? subtotal * (request.Discount / 100)
                : request.Discount;
            if (discountValue > subtotal)
                throw new BusinessException("Desconto não pode ser maior que o subtotal dos itens.");
        }

        var count = await repo.CountByCompanyAsync(companyId, ct);
        var number = $"ORC-{(count + 1):D4}";

        var installmentCount = request.PaymentType == PaymentType.Installment
            ? (request.InstallmentCount is > 1 ? request.InstallmentCount : 2)
            : (int?)null;

        var quote = new Quote
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Number = number,
            ClientId = request.ClientId,
            ResponsibleId = responsibleId,
            Description = request.Description.Trim(),
            ClientNotes = request.ClientNotes?.Trim(),
            InternalNotes = request.InternalNotes?.Trim(),
            Discount = request.Discount,
            DiscountType = request.DiscountType,
            ValidUntil = request.ValidUntil ?? DateTime.UtcNow.Date.AddDays(validityDays),
            Status = QuoteStatus.Draft,
            PaymentType = request.PaymentType,
            InstallmentCount = installmentCount,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        if (request.Items?.Count > 0)
        {
            quote.Items = request.Items.Select(i => new QuoteItem
            {
                Id = Guid.NewGuid(),
                QuoteId = quote.Id,
                Type = i.Type,
                Description = i.Description,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList();
        }

        await repo.AddAsync(quote, ct);

        quote.Client = client;
        return GetQuotesUseCase.ToResponse(quote);
    }
}
