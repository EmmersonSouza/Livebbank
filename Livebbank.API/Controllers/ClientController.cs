using FiancaAluguel.Common.Models;
using FiancaAluguel.Models.Models.Auth;
using FiancaAluguel.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Livebbank.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClientController : ControllerBase
{
    private readonly IClientService _clientService;

    public ClientController(IClientService clientService)
    {
        _clientService = clientService;
    }

    /// <summary>
    /// Onboarding completo: Registra uma nova agência + cria credenciais API
    /// ENDPOINT PÚBLICO - Não requer autenticação
    /// </summary>
    /// <param name="request">Dados completos da agência para onboarding</param>
    /// <returns>Dados da agência criada + credenciais API</returns>
    [HttpPost("onboard")]
    [AllowAnonymous] // Permite acesso sem autenticação
    public async Task<ActionResult<ApiResponse<AgencyOnboardingResponse>>> OnboardAgency([FromBody] AgencyOnboardingRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                return BadRequest(ApiResponse<AgencyOnboardingResponse>.ErrorResponse(
                    "Dados de entrada inválidos",
                    400,
                    errors));
            }

            var result = await _clientService.OnboardAgencyAsync(request);

            if (result == null)
            {
                return BadRequest(ApiResponse<AgencyOnboardingResponse>.ErrorResponse(
                    "Não foi possível completar o onboarding da agência",
                    400));
            }

            return Ok(ApiResponse<AgencyOnboardingResponse>.SuccessResponse(
                result,
                "Agência registrada com sucesso! Guarde as credenciais em local seguro."));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<AgencyOnboardingResponse>.ErrorResponse(
                ex.Message,
                409));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<AgencyOnboardingResponse>.ServerErrorResponse(
                "Erro interno do servidor ao fazer onboarding da agência",
                ex));
        }
    }

    /// <summary>
    /// Registra um novo cliente para uma Imobiliária EXISTENTE
    /// Requer autenticação
    /// </summary>
    /// <param name="request">Dados de registro do cliente (requer RealStateAgencyId)</param>
    /// <returns>Credenciais do cliente (ClientId, ClientSecret e ApiKey)</returns>
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<ClientCredentialsResponse>>> RegisterClient([FromBody] RegisterClientRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                return BadRequest(ApiResponse<ClientCredentialsResponse>.ErrorResponse(
                    "Dados de entrada inválidos",
                    400,
                    errors));
            }

            var credentials = await _clientService.RegisterClientAsync(request);

            if (credentials == null)
            {
                return BadRequest(ApiResponse<ClientCredentialsResponse>.ErrorResponse(
                    "Não foi possível registrar o cliente",
                    400));
            }

            return Ok(ApiResponse<ClientCredentialsResponse>.SuccessResponse(
                credentials,
                "Cliente registrado com sucesso. Guarde estas credenciais em local seguro!"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<ClientCredentialsResponse>.ErrorResponse(
                ex.Message,
                400));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<ClientCredentialsResponse>.ErrorResponse(
                ex.Message,
                409));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<ClientCredentialsResponse>.ServerErrorResponse(
                "Erro interno do servidor ao registrar cliente",
                ex));
        }
    }

    /// <summary>
    /// Regenera apenas a ApiKey do cliente (mantém ClientId e ClientSecret)
    /// </summary>
    /// <param name="request">ClientId e ClientSecret para autenticação</param>
    /// <returns>Novas credenciais com nova ApiKey</returns>
    [HttpPost("regenerate-apikey")]
    public async Task<ActionResult<ApiResponse<ClientCredentialsResponse>>> RegenerateApiKey([FromBody] RegenerateApiKeyRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                return BadRequest(ApiResponse<ClientCredentialsResponse>.ErrorResponse(
                    "Dados de entrada inválidos",
                    400,
                    errors));
            }

            var credentials = await _clientService.RegenerateApiKeyAsync(request);

            if (credentials == null)
            {
                return Unauthorized(ApiResponse<ClientCredentialsResponse>.ErrorResponse(
                    "Credenciais inválidas. Verifique o ClientId e ClientSecret.",
                    401));
            }

            return Ok(ApiResponse<ClientCredentialsResponse>.SuccessResponse(
                credentials,
                "ApiKey regenerada com sucesso"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<ClientCredentialsResponse>.ServerErrorResponse(
                "Erro interno do servidor ao regenerar ApiKey",
                ex));
        }
    }

    /// <summary>
    /// Regenera todas as credenciais do cliente (ClientSecret e ApiKey)
    /// ATENÇÃO: Use este endpoint com cautela, pois invalidará as credenciais anteriores
    /// </summary>
    /// <param name="clientId">ClientId do cliente</param>
    /// <returns>Novas credenciais completas</returns>
    [HttpPost("regenerate-credentials/{clientId}")]
    public async Task<ActionResult<ApiResponse<ClientCredentialsResponse>>> RegenerateCredentials(string clientId)
    {
        try
        {
            var credentials = await _clientService.RegenerateCredentialsAsync(clientId);

            if (credentials == null)
            {
                return NotFound(ApiResponse<ClientCredentialsResponse>.ErrorResponse(
                    "Cliente não encontrado",
                    404));
            }

            return Ok(ApiResponse<ClientCredentialsResponse>.SuccessResponse(
                credentials,
                "Credenciais regeneradas com sucesso. Guarde em local seguro!"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<ClientCredentialsResponse>.ServerErrorResponse(
                "Erro interno do servidor ao regenerar credenciais",
                ex));
        }
    }

    /// <summary>
    /// Autentica usando apenas a ApiKey e retorna um token JWT
    /// Este é o método mais simples para autenticação rápida
    /// </summary>
    /// <param name="request">ApiKey para autenticação</param>
    /// <returns>Token de acesso JWT</returns>
    [HttpPost("auth/apikey")]
    public async Task<ActionResult<ApiResponse<TokenResponse>>> AuthenticateWithApiKey([FromBody] ApiKeyAuthRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                return BadRequest(ApiResponse<TokenResponse>.ErrorResponse(
                    "Dados de entrada inválidos",
                    400,
                    errors));
            }

            var tokenResponse = await _clientService.AuthenticateWithApiKeyAsync(request.ApiKey);

            if (tokenResponse == null)
            {
                return Unauthorized(ApiResponse<TokenResponse>.ErrorResponse(
                    "ApiKey inválida ou cliente inativo",
                    401));
            }

            return Ok(ApiResponse<TokenResponse>.SuccessResponse(
                tokenResponse,
                "Autenticação realizada com sucesso"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<TokenResponse>.ServerErrorResponse(
                "Erro interno do servidor ao autenticar com ApiKey",
                ex));
        }
    }

    /// <summary>
    /// Busca o cliente pelo ExternalId (ID do WordPress ou outro sistema)
    /// </summary>
    /// <param name="externalId">ID externo da agência (ex: ID do WordPress)</param>
    /// <returns>Informações do cliente da imobiliária</returns>
    [HttpGet("external/{externalId}")]
    public async Task<ActionResult<ApiResponse<Client>>> GetByExternalId(string externalId)
    {
        try
        {
            var client = await _clientService.GetByExternalIdAsync(externalId);

            if (client == null)
            {
                return NotFound(ApiResponse<Client>.ErrorResponse(
                    $"Cliente não encontrado para ExternalId: {externalId}",
                    404));
            }

            return Ok(ApiResponse<Client>.SuccessResponse(
                client,
                "Cliente encontrado com sucesso"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<Client>.ServerErrorResponse(
                "Erro interno do servidor ao buscar cliente por ExternalId",
                ex));
        }
    }

    /// <summary>
    /// Busca o cliente pelo ID interno da agência (API .NET)
    /// </summary>
    /// <param name="agencyId">ID da imobiliária (gerado pela API)</param>
    /// <returns>Informações do cliente da imobiliária</returns>
    [HttpGet("agency/{agencyId}")]
    public async Task<ActionResult<ApiResponse<Client>>> GetByAgencyId(long agencyId)
    {
        try
        {
            var client = await _clientService.GetByAgencyIdAsync(agencyId);

            if (client == null)
            {
                return NotFound(ApiResponse<Client>.ErrorResponse(
                    "Imobiliária não encontrada ou sem cliente associado",
                    404));
            }

            return Ok(ApiResponse<Client>.SuccessResponse(
                client,
                "Cliente encontrado com sucesso"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<Client>.ServerErrorResponse(
                "Erro interno do servidor ao buscar cliente por imobiliária",
                ex));
        }
    }

    /// <summary>
    /// Lista todos os clientes ativos (para WordPress cachear ApiKeys)
    /// ATENÇÃO: Este endpoint deve ser protegido! Apenas para uso interno do WordPress
    /// </summary>
    /// <returns>Lista de clientes com suas ApiKeys</returns>
    [HttpGet("list")]
    public async Task<ActionResult<ApiResponse<IEnumerable<object>>>> ListClients()
    {
        try
        {
            // TODO: Adicionar autenticação específica para este endpoint
            // Sugestão: API Key master do WordPress ou IP whitelist
            
            var clients = await _clientService.GetAllActiveClientsAsync();

            var clientList = clients.Select(c => new
            {
                c.ClientId,
                c.ApiKey,
                c.Name,
                c.RealStateAgencyId,
                AgencyName = c.RealStateAgency?.Information?.Name ?? "",
                AgencyCnpj = c.RealStateAgency?.Information?.Cnpj ?? "",
                c.IsActive,
                c.CreatedAt
            });

            return Ok(ApiResponse<IEnumerable<object>>.SuccessResponse(
                clientList,
                $"{clientList.Count()} clientes encontrados"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<IEnumerable<object>>.ServerErrorResponse(
                "Erro interno do servidor ao listar clientes",
                ex));
        }
    }

    /// <summary>
    /// Desativa um cliente
    /// </summary>
    /// <param name="clientId">ClientId do cliente a ser desativado</param>
    /// <returns>Confirmação da desativação</returns>
    [HttpPost("deactivate/{clientId}")]
    public async Task<ActionResult<ApiResponse<object>>> DeactivateClient(string clientId)
    {
        try
        {
            var success = await _clientService.DeactivateClientAsync(clientId);

            if (!success)
            {
                return NotFound(ApiResponse<object>.ErrorResponse(
                    "Cliente não encontrado",
                    404));
            }

            return Ok(ApiResponse<object>.SuccessResponse(
                new { ClientId = clientId, IsActive = false },
                "Cliente desativado com sucesso"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<object>.ServerErrorResponse(
                "Erro interno do servidor ao desativar cliente",
                ex));
        }
    }
}
