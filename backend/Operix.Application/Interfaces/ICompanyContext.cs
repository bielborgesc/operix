namespace Operix.Application.Interfaces;

public interface ICompanyContext
{
    Guid CompanyId { get; }
    Guid UserId { get; }
}
