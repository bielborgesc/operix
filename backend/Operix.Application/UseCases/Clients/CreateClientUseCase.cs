using Operix.Application.DTOs.Clients;
using Operix.Application.Helpers;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
using Operix.Domain.Exceptions;
using Operix.Domain.ValueObjects;

namespace Operix.Application.UseCases.Clients;

public class CreateClientUseCase(IClientRepository clientRepo)
{
    public async Task<ClientResponse> ExecuteAsync(Guid companyId, CreateClientRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new BusinessException("Nome é obrigatório.");
        if (string.IsNullOrWhiteSpace(request.Phone))
            throw new BusinessException("Telefone é obrigatório.");

        ValidateDocument(request.Type, request.Document);

        var client = new Client
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Name = request.Name.Trim(),
            Type = request.Type,
            Document = string.IsNullOrWhiteSpace(request.Document) ? null : request.Document.Trim(),
            Phone = request.Phone.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            Address = new Address
            {
                ZipCode = request.ZipCode,
                Street = request.Street,
                Number = request.Number,
                Complement = request.Complement,
                Neighborhood = request.Neighborhood,
                City = request.City,
                State = request.State
            },
            CreatedAt = DateTime.UtcNow
        };

        await clientRepo.AddAsync(client, ct);
        return GetClientsUseCase.ToResponse(client);
    }

    private static void ValidateDocument(ClientType type, string? document)
    {
        if (string.IsNullOrWhiteSpace(document)) return;

        if (type == ClientType.Individual && !DocumentValidator.IsValidCpf(document))
            throw new BusinessException("CPF inválido.");
        if (type == ClientType.Company && !DocumentValidator.IsValidCnpj(document))
            throw new BusinessException("CNPJ inválido.");
    }
}
