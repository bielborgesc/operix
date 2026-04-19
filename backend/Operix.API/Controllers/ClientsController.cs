using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.Application.DTOs.Clients;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Clients;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/clients")]
[Authorize]
public class ClientsController(
    ICompanyContext companyContext,
    GetClientsUseCase getClients,
    CreateClientUseCase createClient,
    GetClientUseCase getClient,
    UpdateClientUseCase updateClient,
    DeleteClientUseCase deleteClient,
    LookupAddressUseCase lookupAddress) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await getClients.ExecuteAsync(companyContext.CompanyId, search, page, pageSize, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateClientRequest request, CancellationToken ct)
    {
        var result = await createClient.ExecuteAsync(companyContext.CompanyId, request, ct);
        return Created($"api/clients/{result.Id}", new { success = true, message = "Cliente criado com sucesso.", data = result });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await getClient.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateClientRequest request, CancellationToken ct)
    {
        var result = await updateClient.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Ok(new { success = true, message = "Cliente atualizado.", data = result });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await deleteClient.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "Cliente removido." });
    }

    [HttpGet("address/{zipCode}")]
    public async Task<IActionResult> LookupAddress(string zipCode, CancellationToken ct)
    {
        var result = await lookupAddress.ExecuteAsync(zipCode, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }
}
