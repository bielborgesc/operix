using Operix.Application.DTOs.Settings;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Application.UseCases.Settings;

public class UpdateCompanySettingsUseCase(ICompanySettingsRepository settingsRepo)
{
    public async Task<CompanySettingsResponse> ExecuteAsync(
        Guid companyId, UpdateCompanySettingsRequest request, CancellationToken ct = default)
    {
        var settings = await settingsRepo.GetByCompanyIdAsync(companyId, ct);

        if (settings is null)
        {
            settings = new CompanySettings
            {
                Id = Guid.NewGuid(),
                CompanyId = companyId,
                QuoteDefaultValidityDays = request.QuoteDefaultValidityDays,
                QuoteAutoCreateOrder = request.QuoteAutoCreateOrder,
                QuoteDefaultClientNotes = request.QuoteDefaultClientNotes
            };
            await settingsRepo.AddAsync(settings, ct);
        }
        else
        {
            settings.QuoteDefaultValidityDays = request.QuoteDefaultValidityDays;
            settings.QuoteAutoCreateOrder = request.QuoteAutoCreateOrder;
            settings.QuoteDefaultClientNotes = request.QuoteDefaultClientNotes;
            await settingsRepo.UpdateAsync(settings, ct);
        }

        return new CompanySettingsResponse(
            settings.QuoteDefaultValidityDays,
            settings.QuoteAutoCreateOrder,
            settings.QuoteDefaultClientNotes);
    }
}
