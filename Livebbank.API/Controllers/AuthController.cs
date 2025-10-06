using FiancaAluguel.Common.Models;
using FiancaAluguel.Models.Models.Auth;
using FiancaAluguel.Service;
using Microsoft.AspNetCore.Mvc;

namespace Livebbank.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Gera um token de acesso para clientes autenticados
    /// </summary>
    /// <param name="request">Credenciais do cliente (ClientId e ClientSecret)</param>
    /// <returns>Token de acesso JWT</returns>
    [HttpPost("token")]
    public async Task<ActionResult<ApiResponse<TokenResponse>>> GenerateToken([FromBody] TokenRequest request)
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

            var tokenResponse = await _authService.GenerateTokenAsync(request);

            if (tokenResponse == null)
            {
                return Unauthorized(ApiResponse<TokenResponse>.ErrorResponse(
                    "Credenciais inválidas. Verifique o ClientId e ClientSecret.",
                    401));
            }

            return Ok(ApiResponse<TokenResponse>.SuccessResponse(
                tokenResponse, 
                "Token gerado com sucesso"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<TokenResponse>.ServerErrorResponse(
                "Erro interno do servidor ao gerar token", 
                ex));
        }
    }

    /// <summary>
    /// Valida um token de acesso
    /// </summary>
    /// <param name="token">Token JWT para validação</param>
    /// <returns>Status de validação do token</returns>
    [HttpPost("validate")]
    public async Task<ActionResult<ApiResponse<object>>> ValidateToken([FromBody] ValidateTokenRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Token))
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(
                    "Token é obrigatório", 
                    400));
            }

            var isValid = await _authService.ValidateTokenAsync(request.Token);

            if (!isValid)
            {
                return Unauthorized(ApiResponse<object>.ErrorResponse(
                    "Token inválido ou expirado",
                    401));
            }

            var clientId = await _authService.GetClientIdFromTokenAsync(request.Token);

            return Ok(ApiResponse<object>.SuccessResponse(
                new { IsValid = true, ClientId = clientId }, 
                "Token válido"));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiResponse<object>.ServerErrorResponse(
                "Erro interno do servidor ao validar token", 
                ex));
        }
    }
}

public class ValidateTokenRequest
{
    public string Token { get; set; } = string.Empty;
}
