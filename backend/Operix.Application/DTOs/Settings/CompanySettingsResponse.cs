using System.ComponentModel.DataAnnotations;

namespace Operix.Application.DTOs.Settings;

public record CompanySettingsResponse(
    int QuoteDefaultValidityDays,
    bool QuoteAutoCreateOrder,
    string? QuoteDefaultClientNotes
);

public record UpdateCompanySettingsRequest(
    int QuoteDefaultValidityDays,
    bool QuoteAutoCreateOrder,
    [StringLength(FieldLimits.Notes)] string? QuoteDefaultClientNotes
);
