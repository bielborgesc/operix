using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.Application.Interfaces;

public interface ICompanyRepository
{
    Task<List<(Company Company, CompanyRole Role)>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<Company?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Company company, CancellationToken ct = default);
    Task UpdateAsync(Company company, CancellationToken ct = default);

    /// <summary>Atomically reserves the next service order number of the company.</summary>
    Task<int> NextServiceOrderNumberAsync(Guid companyId, CancellationToken ct = default);

    /// <summary>Atomically reserves the next quote number of the company.</summary>
    Task<int> NextQuoteNumberAsync(Guid companyId, CancellationToken ct = default);

    /// <summary>Atomically reserves the next sale number of the company.</summary>
    Task<int> NextSaleNumberAsync(Guid companyId, CancellationToken ct = default);
}
