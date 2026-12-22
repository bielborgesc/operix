using Operix.Application.Common;
using Operix.Application.DTOs.Clients;
using Operix.Application.DTOs.Companies;
using Operix.Application.Interfaces;

namespace Operix.Application.UseCases.Clients;

public class GetClientsUseCase(IClientRepository clientRepo)
{
    public async Task<PagedResponse<ClientResponse>> ExecuteAsync(
        Guid companyId, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        var (items, total) = await clientRepo.GetPagedAsync(companyId, search, page, pageSize, ct);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);

        return new PagedResponse<ClientResponse>(
            items.Select(ToResponse).ToList(),
            total, page, pageSize, totalPages);
    }

    /// <summary>Technicians get only name and phone, and only of clients in their own service orders.</summary>
    public async Task<PagedResponse<ClientContactResponse>> ExecuteForTechnicianAsync(
        CompanyRequester technician, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);

        var (items, total) = await clientRepo.GetPagedForAssigneeAsync(
            technician.CompanyId, technician.UserId, search, page, pageSize, ct);

        return new PagedResponse<ClientContactResponse>(
            items.Select(ToContact).ToList(),
            total, page, pageSize, Paging.TotalPages(total, pageSize));
    }

    internal static ClientContactResponse ToContact(Domain.Entities.Client c) => new(c.Id, c.Name, c.Phone);

    internal static ClientResponse ToResponse(Domain.Entities.Client c) => new(
        c.Id, c.Name, c.Type, c.Document, c.Phone, c.Email,
        c.Address is null ? null : new AddressDto(c.Address.ZipCode, c.Address.Street, c.Address.Number,
            c.Address.Complement, c.Address.Neighborhood, c.Address.City, c.Address.State),
        c.Notes, c.CreatedAt);
}
