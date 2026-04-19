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
}
