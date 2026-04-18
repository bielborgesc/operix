using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Operix.Application.Interfaces;
using Operix.Domain.Enums;

namespace Operix.API.Filters;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class RequireRoleAttribute(params CompanyRole[] roles) : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var companyContext = context.HttpContext.RequestServices.GetRequiredService<ICompanyContext>();
        var memberRepo = context.HttpContext.RequestServices.GetRequiredService<ICompanyMemberRepository>();

        if (companyContext.CompanyId == Guid.Empty || companyContext.UserId == Guid.Empty)
        {
            context.Result = new ObjectResult(new { success = false, message = "Empresa não selecionada." })
            { StatusCode = StatusCodes.Status403Forbidden };
            return;
        }

        var member = await memberRepo.GetByUserAndCompanyAsync(companyContext.UserId, companyContext.CompanyId);

        if (member == null || member.Status != MemberStatus.Active || !roles.Contains(member.Role))
        {
            context.Result = new ObjectResult(new { success = false, message = "Acesso negado." })
            { StatusCode = StatusCodes.Status403Forbidden };
            return;
        }

        await next();
    }
}
