using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Operix.API.Common;
using Operix.Application.DTOs.Companies;
using Operix.Application.DTOs.Members;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Companies;
using Operix.Application.UseCases.Members;

namespace Operix.API.Controllers;

// These routes take the company from the {id} route value; each use case checks the membership itself.
[ApiController]
[Route("api/companies")]
[Authorize]
public class CompaniesController(
    ICompanyContext companyContext,
    GetCompaniesUseCase getCompanies,
    CreateCompanyUseCase createCompany,
    GetCompanyUseCase getCompany,
    UpdateCompanyUseCase updateCompany,
    GetMembersUseCase getMembers,
    InviteMemberUseCase inviteMember,
    RegenerateInviteLinkUseCase regenerateInviteLink,
    AcceptInviteUseCase acceptInvite,
    UpdateMemberRoleUseCase updateMemberRole,
    RemoveMemberUseCase removeMember) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await getCompanies.ExecuteAsync(companyContext.UserId, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCompanyRequest request, CancellationToken ct)
    {
        var result = await createCompany.ExecuteAsync(companyContext.UserId, request, ct);
        return Created($"api/companies/{result.Id}", ApiResponse.Ok("Empresa criada com sucesso.", result));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await getCompany.ExecuteAsync(companyContext.UserId, id, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCompanyRequest request, CancellationToken ct)
    {
        var result = await updateCompany.ExecuteAsync(companyContext.UserId, id, request, ct);
        return Ok(ApiResponse.Ok("Empresa atualizada.", result));
    }

    [HttpGet("{id:guid}/members")]
    public async Task<IActionResult> GetMembers(Guid id, CancellationToken ct)
    {
        var result = await getMembers.ExecuteAsync(companyContext.UserId, id, ct);
        return Ok(ApiResponse.Ok("ok", result));
    }

    [HttpPost("{id:guid}/members/invite")]
    public async Task<IActionResult> Invite(Guid id, [FromBody] InviteMemberRequest request, CancellationToken ct)
    {
        var result = await inviteMember.ExecuteAsync(companyContext.UserId, id, request, ct);
        return Ok(ApiResponse.Ok("Convite criado.", result));
    }

    /// <summary>Creates a new link for a pending invite; the previous link stops working.</summary>
    [HttpPost("{id:guid}/members/{memberId:guid}/invite-link")]
    public async Task<IActionResult> RegenerateInviteLink(Guid id, Guid memberId, CancellationToken ct)
    {
        var result = await regenerateInviteLink.ExecuteAsync(companyContext.UserId, id, memberId, ct);
        return Ok(ApiResponse.Ok("Novo link de convite gerado.", result));
    }

    [HttpPost("invites/accept")]
    public async Task<IActionResult> AcceptInvite([FromBody] AcceptInviteRequest request, CancellationToken ct)
    {
        await acceptInvite.ExecuteAsync(request.Token, companyContext.UserId, ct);
        return Ok(ApiResponse.Ok("Convite aceito. Bem-vindo à empresa!"));
    }

    [HttpPut("{id:guid}/members/{memberId:guid}/role")]
    public async Task<IActionResult> UpdateRole(Guid id, Guid memberId, [FromBody] UpdateMemberRoleRequest request, CancellationToken ct)
    {
        await updateMemberRole.ExecuteAsync(companyContext.UserId, id, memberId, request.Role, ct);
        return Ok(ApiResponse.Ok("Papel atualizado com sucesso."));
    }

    [HttpDelete("{id:guid}/members/{memberId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid memberId, CancellationToken ct)
    {
        await removeMember.ExecuteAsync(companyContext.UserId, id, memberId, ct);
        return Ok(ApiResponse.Ok("Membro removido."));
    }
}
