using Operix.Domain.Enums;

namespace Operix.Application.Interfaces;

/// <summary>
/// The company and user of the current request. The API validates the membership
/// before any use case runs, so these values can be trusted.
/// </summary>
public interface ICompanyContext
{
    Guid CompanyId { get; }
    Guid UserId { get; }
    CompanyRole? Role { get; }
}
