using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Operix.API.Common;
using Operix.Application.Interfaces;
using Operix.Domain.Entities;
using Operix.Domain.Enums;

namespace Operix.API.Security;

/// <summary>
/// Stock and point of sale exist only for companies that sell products (BusinessType ProductOnly
/// or Both). Runs after <see cref="CompanyAccessAttribute"/>, which has already resolved the membership.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public class ProductModuleAttribute : Attribute, IAsyncAuthorizationFilter, IOrderedFilter
{
    // Higher than the default 0 of CompanyAccess, so 401/400/403 for access come first.
    public int Order => 1;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        if (http.Items[CompanyAccessAttribute.MembershipItemKey] is not CompanyMember membership)
        {
            context.Result = Forbidden("Você não tem acesso a esta empresa.");
            return;
        }

        var companyRepo = http.RequestServices.GetRequiredService<ICompanyRepository>();
        var company = await companyRepo.GetByIdAsync(membership.CompanyId, http.RequestAborted);
        if (company is null || company.BusinessType == BusinessType.ServiceOnly)
            context.Result = Forbidden("Estoque e PDV não estão ativos para esta empresa. Altere o tipo de negócio nas configurações.");
    }

    private static ObjectResult Forbidden(string message) =>
        new(ApiResponse.Error(message)) { StatusCode = StatusCodes.Status403Forbidden };
}
