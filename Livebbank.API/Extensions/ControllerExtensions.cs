using Microsoft.AspNetCore.Mvc;

namespace Livebbank.API.Extensions;

/// <summary>
/// Extensões para facilitar acesso aos dados da agência nos controllers
/// </summary>
public static class ControllerExtensions
{
    /// <summary>
    /// Obtém o AgencyId do token JWT do usuário autenticado
    /// Requer uso do [RequireAgency] attribute
    /// </summary>
    public static long GetAgencyId(this ControllerBase controller)
    {
        if (controller.HttpContext.Items.TryGetValue("AgencyId", out var agencyId))
        {
            return (long)agencyId;
        }
        
        throw new InvalidOperationException("AgencyId não encontrado. Certifique-se de usar [RequireAgency] attribute.");
    }

    /// <summary>
    /// Obtém o nome da agência do token JWT
    /// </summary>
    public static string GetAgencyName(this ControllerBase controller)
    {
        if (controller.HttpContext.Items.TryGetValue("AgencyName", out var agencyName))
        {
            return agencyName?.ToString() ?? "";
        }
        
        return "";
    }

    /// <summary>
    /// Obtém o ClientId do token JWT
    /// </summary>
    public static string GetClientId(this ControllerBase controller)
    {
        if (controller.HttpContext.Items.TryGetValue("ClientId", out var clientId))
        {
            return clientId?.ToString() ?? "";
        }
        
        return "";
    }

    /// <summary>
    /// Tenta obter o AgencyId (retorna null se não encontrado)
    /// </summary>
    public static long? TryGetAgencyId(this ControllerBase controller)
    {
        if (controller.HttpContext.Items.TryGetValue("AgencyId", out var agencyId))
        {
            return (long)agencyId;
        }
        
        return null;
    }
}
