using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Clients;

public class DeleteClientUseCase(IClientRepository clientRepo)
{
    public async Task ExecuteAsync(Guid companyId, Guid clientId, CancellationToken ct = default)
    {
        var client = await clientRepo.GetByIdAsync(clientId, companyId, ct)
            ?? throw new NotFoundException("Cliente não encontrado.");

        // Orders, quotes and financial entries are history: deleting the client would erase or orphan them.
        if (await clientRepo.HasLinkedRecordsAsync(clientId, companyId, ct))
            throw new BusinessException("Não é possível excluir um cliente com ordens de serviço, orçamentos ou lançamentos financeiros.");

        await clientRepo.DeleteAsync(client, ct);
    }
}
