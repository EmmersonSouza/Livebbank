using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;

namespace Livebbank.API.Attributes;

/// <summary>
/// Valida que o token JWT contém agency_id e adiciona ao HttpContext
/// Usado para garantir isolamento multi-tenant
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RequireAgencyAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var user = context.HttpContext.User;

        if (!user.Identity?.IsAuthenticated ?? true)
        {
            context.Result = new UnauthorizedObjectResult(new
            {
                success = false,
                message = "Autenticação necessária",
                statusCode = 401
            });
            return;
        }

        // Extrair agency_id do token
        var agencyIdClaim = user.FindFirst("agency_id")?.Value;
        
        if (string.IsNullOrEmpty(agencyIdClaim))
        {
            context.Result = new UnauthorizedObjectResult(new
            {
                success = false,
                message = "Token inválido: agency_id não encontrado",
                statusCode = 401
            });
            return;
        }

        if (!long.TryParse(agencyIdClaim, out long agencyId))
        {
            context.Result = new UnauthorizedObjectResult(new
            {
                success = false,
                message = "Token inválido: agency_id inválido",
                statusCode = 401
            });
            return;
        }

        // Adicionar agency_id ao HttpContext para uso nos controllers
        context.HttpContext.Items["AgencyId"] = agencyId;
        context.HttpContext.Items["AgencyName"] = user.FindFirst("agency_name")?.Value ?? "";
        context.HttpContext.Items["ClientId"] = user.FindFirst("client_id")?.Value ?? "";

        base.OnActionExecuting(context);
    }
}
