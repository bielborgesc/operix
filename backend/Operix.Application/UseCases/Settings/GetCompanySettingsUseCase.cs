using Operix.Application.DTOs.Settings;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;

namespace Operix.Application.UseCases.Settings;

public class GetCompanySettingsUseCase(ICompanySettingsRepository settingsRepo)
{
    public async Task<CompanySettingsResponse> ExecuteAsync(Guid companyId, CancellationToken ct = default)
    {
        var settings = await settingsRepo.GetByCompanyIdAsync(companyId, ct)
            ?? new CompanySettings { CompanyId = companyId };

        return new CompanySettingsResponse(
            settings.QuoteDefaultValidityDays,
            settings.QuoteAutoCreateOrder,
            settings.QuoteDefaultClientNotes);
    }
}
