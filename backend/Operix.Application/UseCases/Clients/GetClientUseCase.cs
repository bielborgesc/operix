using Operix.Application.Common;
using Operix.Application.DTOs.Clients;
using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Clients;

public class GetClientUseCase(IClientRepository clientRepo)
{
    public async Task<ClientResponse> ExecuteAsync(Guid companyId, Guid clientId, CancellationToken ct = default)
    {
        var client = await clientRepo.GetByIdAsync(clientId, companyId, ct)
            ?? throw new NotFoundException("Cliente não encontrado.");

        return GetClientsUseCase.ToResponse(client);
    }

    /// <summary>A client outside the technician's service orders is reported as not found.</summary>
    public async Task<ClientContactResponse> ExecuteForTechnicianAsync(
        CompanyRequester technician, Guid clientId, CancellationToken ct = default)
    {
        if (!await clientRepo.IsClientOfAssigneeAsync(clientId, technician.CompanyId, technician.UserId, ct))
            throw new NotFoundException("Cliente não encontrado.");

        var client = await clientRepo.GetByIdAsync(clientId, technician.CompanyId, ct)
            ?? throw new NotFoundException("Cliente não encontrado.");

        return GetClientsUseCase.ToContact(client);
    }
}
