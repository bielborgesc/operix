using Operix.Application.Interfaces;
using Operix.Domain.Enums;

namespace Operix.Application.Common;

/// <summary>Who is calling a company-scoped use case, with the role already checked by the API.</summary>
public record CompanyRequester(Guid CompanyId, Guid UserId, CompanyRole Role)
{
    // Technicians only work on the service orders assigned to them.
    public bool IsTechnician => Role == CompanyRole.Technician;

    public static CompanyRequester From(ICompanyContext context) => new(
        context.CompanyId,
        context.UserId,
        context.Role ?? throw new InvalidOperationException("Company membership was not resolved for this request."));
}
