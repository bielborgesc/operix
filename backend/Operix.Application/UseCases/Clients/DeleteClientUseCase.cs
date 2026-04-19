using Operix.Application.Interfaces;
using Operix.Domain.Exceptions;

namespace Operix.Application.UseCases.Clients;

public class DeleteClientUseCase(IClientRepository clientRepo)
{
    public async Task ExecuteAsync(Guid companyId, Guid clientId, CancellationToken ct = default)
    {
        var client = await clientRepo.GetByIdAsync(clientId, companyId, ct)
            ?? throw new NotFoundException("Cliente não encontrado.");

        if (await clientRepo.HasActiveServiceOrdersAsync(clientId, ct))
            throw new BusinessException("Não é possível excluir um cliente com ordens de serviço ativas.");

        await clientRepo.DeleteAsync(client, ct);
    }
}
