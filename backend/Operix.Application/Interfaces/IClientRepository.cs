using Operix.Domain.Entities;

namespace Operix.Application.Interfaces;

public interface IClientRepository
{
    Task<(List<Client> Items, int TotalCount)> GetPagedAsync(Guid companyId, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<Client?> GetByIdAsync(Guid id, Guid companyId, CancellationToken ct = default);
    Task<bool> HasLinkedRecordsAsync(Guid clientId, Guid companyId, CancellationToken ct = default);
    Task AddAsync(Client client, CancellationToken ct = default);
    Task UpdateAsync(Client client, CancellationToken ct = default);
    Task DeleteAsync(Client client, CancellationToken ct = default);
}
