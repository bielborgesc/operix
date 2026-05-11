using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.Application.DTOs.ServiceOrders;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.ServiceOrders;
using Operix.API.Filters;
using Operix.Domain.Enums;

namespace Operix.API.Controllers;

[ApiController]
[Route("api/service-orders")]
[Authorize]
public class ServiceOrdersController(
    ICompanyContext companyContext,
    GetServiceOrdersUseCase getOrders,
    CreateServiceOrderUseCase createOrder,
    GetServiceOrderUseCase getOrder,
    UpdateServiceOrderUseCase updateOrder,
    DeleteServiceOrderUseCase deleteOrder,
    ChangeServiceOrderStatusUseCase changeStatus) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] ServiceOrderStatus? status,
        [FromQuery] Guid? clientId,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await getOrders.ExecuteAsync(companyContext.CompanyId, search, status, clientId, startDate, endDate, page, pageSize, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateServiceOrderRequest request, CancellationToken ct)
    {
        var result = await createOrder.ExecuteAsync(companyContext.CompanyId, companyContext.UserId, request, ct);
        return Created($"api/service-orders/{result.Id}", new { success = true, message = "OS criada com sucesso.", data = result });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await getOrder.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "ok", data = result });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateServiceOrderRequest request, CancellationToken ct)
    {
        var result = await updateOrder.ExecuteAsync(companyContext.CompanyId, id, request, ct);
        return Ok(new { success = true, message = "OS atualizada.", data = result });
    }

    [HttpDelete("{id:guid}")]
    [RequireRole(CompanyRole.Owner, CompanyRole.Partner)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await deleteOrder.ExecuteAsync(companyContext.CompanyId, id, ct);
        return Ok(new { success = true, message = "OS removida." });
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] ChangeStatusRequest request, CancellationToken ct)
    {
        var result = await changeStatus.ExecuteAsync(companyContext.CompanyId, id, companyContext.UserId, request, ct);
        return Ok(new { success = true, message = "Status atualizado.", data = result });
    }
}
