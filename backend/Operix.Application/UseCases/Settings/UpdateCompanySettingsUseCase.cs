using Operix.Application.DTOs.Settings;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Settings;

public class UpdateCompanySettingsUseCase(ICompanySettingsRepository settingsRepo)
{
    public const int MinValidityDays = 1;
    public const int MaxValidityDays = 365;

    public async Task<CompanySettingsResponse> ExecuteAsync(
        Guid companyId, UpdateCompanySettingsRequest request, CancellationToken ct = default)
    {
        if (request.QuoteDefaultValidityDays is < MinValidityDays or > MaxValidityDays)
            throw new BusinessException($"A validade padrão deve ficar entre {MinValidityDays} e {MaxValidityDays} dias.");

        var settings = await settingsRepo.GetByCompanyIdAsync(companyId, ct);
        var isNew = settings is null;
        settings ??= new CompanySettings { Id = Guid.NewGuid(), CompanyId = companyId };

        settings.QuoteDefaultValidityDays = request.QuoteDefaultValidityDays;
        settings.QuoteAutoCreateOrder = request.QuoteAutoCreateOrder;
        settings.QuoteDefaultClientNotes = string.IsNullOrWhiteSpace(request.QuoteDefaultClientNotes)
            ? null
            : request.QuoteDefaultClientNotes.Trim();

        if (isNew)
            await settingsRepo.AddAsync(settings, ct);
        else
            await settingsRepo.UpdateAsync(settings, ct);

        return new CompanySettingsResponse(
            settings.QuoteDefaultValidityDays,
            settings.QuoteAutoCreateOrder,
            settings.QuoteDefaultClientNotes);
    }
}
