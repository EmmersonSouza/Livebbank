using FiancaAluguel.Common.Models;
using FiancaAluguel.Models.DTOs.Scoring;
using FiancaAluguel.Models.Models.Scoring;
using FiancaAluguel.Service;
using Livebbank.API.Attributes;
using Livebbank.API.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Livebbank.API.Controllers;

/// <summary>
/// Controller para análise de score e planos de fiança
/// Requer autenticação e valida isolamento por agência
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Authorize]
[RequireAgency] // Garante que apenas usuários com agency_id válido no token podem acessar
public class ScoringController : ControllerBase
{
    private readonly IScoringService _scoringService;
    private readonly ILogger<ScoringController> _logger;

    public ScoringController(
        IScoringService scoringService,
        ILogger<ScoringController> logger)
    {
        _scoringService = scoringService ?? throw new ArgumentNullException(nameof(scoringService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Solicita análise de score para requisitantes
    /// </summary>
    /// <param name="solicitacao">Dados da solicitação de análise</param>
    /// <returns>Resultado da análise de score</returns>
    [HttpPost("analise")]
    [ProducesResponseType(typeof(ApiResponse<ResultadoAnaliseScoreDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<ResultadoAnaliseScoreDto>>> SolicitarAnaliseScore(
        [FromBody] SolicitacaoAnaliseScoreDto solicitacao)
    {
        try
        {
            // Obter agency_id do token JWT (garantido pelo [RequireAgency])
            var agencyId = this.GetAgencyId();
            var agencyName = this.GetAgencyName();

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                return BadRequest(ApiResponse<object>.ErrorResponse(
                    "Dados de entrada inválidos", StatusCodes.Status400BadRequest, errors));
            }

            _logger.LogInformation("Agência {AgencyName} (ID: {AgencyId}) solicitou análise de score para {TipoAnalise}",
                agencyName, agencyId, solicitacao.TipoAnalise);

            // TODO: Passar agencyId para o service garantir isolamento no repository
            var resultado = await _scoringService.SolicitarAnaliseScoreAsync(solicitacao);

            return Ok(ApiResponse<ResultadoAnaliseScoreDto>.SuccessResponse(
                resultado,
                "Análise de score realizada com sucesso"));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Dados inválidos na solicitação de análise de score");
            return BadRequest(ApiResponse<object>.ErrorResponse(
                "Dados inválidos: " + ex.Message, StatusCodes.Status400BadRequest));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro interno ao processar análise de score");
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse<object>.ErrorResponse("Erro interno do servidor", StatusCodes.Status500InternalServerError));
        }
    }

    /// <summary>
    /// Consulta o resultado de uma análise de score
    /// </summary>
    /// <param name="analiseId">ID da análise</param>
    /// <returns>Resultado da análise</returns>
    [HttpGet("analise/{analiseId}")]
    [ProducesResponseType(typeof(ApiResponse<ResultadoAnaliseScoreDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<ResultadoAnaliseScoreDto>>> ConsultarAnaliseScore(long analiseId)
    {
        try
        {
            var resultado = await _scoringService.ConsultarResultadoAnaliseAsync(analiseId);

            if (resultado == null)
            {
                return NotFound(ApiResponse<object>.ErrorResponse(
                    "Análise de score não encontrada", StatusCodes.Status404NotFound));
            }

            return Ok(ApiResponse<ResultadoAnaliseScoreDto>.SuccessResponse(
                resultado,
                "Análise de score encontrada"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao consultar análise de score {AnaliseId}", analiseId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse<object>.ErrorResponse("Erro interno do servidor", StatusCodes.Status500InternalServerError));
        }
    }

    /// <summary>
    /// Adiciona mais requisitantes a uma análise existente
    /// </summary>
    /// <param name="analiseId">ID da análise</param>
    /// <param name="novosRequisitantes">Lista de novos requisitantes</param>
    /// <returns>Resultado atualizado da análise</returns>
    [HttpPost("analise/{analiseId}/adicionar-requisitantes")]
    [ProducesResponseType(typeof(ApiResponse<ResultadoAnaliseScoreDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<ResultadoAnaliseScoreDto>>> AdicionarRequisitantes(
        long analiseId,
        [FromBody] List<RequisitanteDto> novosRequisitantes)
    {
        try
        {
            _logger.LogInformation("Adicionando {Quantidade} requisitantes à análise {AnaliseId}",
                novosRequisitantes.Count, analiseId);

            var resultado = await _scoringService.AdicionarRequisitantesAsync(analiseId, novosRequisitantes);

            return Ok(ApiResponse<ResultadoAnaliseScoreDto>.SuccessResponse(
                resultado,
                "Requisitantes adicionados com sucesso"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(ex.Message, StatusCodes.Status404NotFound));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResponse(
                "Dados inválidos: " + ex.Message, StatusCodes.Status400BadRequest));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao adicionar requisitantes à análise {AnaliseId}", analiseId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse<object>.ErrorResponse("Erro interno do servidor", StatusCodes.Status500InternalServerError));
        }
    }

    /// <summary>
    /// Obtém todos os planos disponíveis
    /// </summary>
    /// <returns>Lista de planos de fiança</returns>
    [HttpGet("planos")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<PlanoFianca>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<IEnumerable<PlanoFianca>>>> ObterPlanosDisponiveis()
    {
        try
        {
            var planos = await _scoringService.ObterPlanosDisponiveisAsync();

            return Ok(ApiResponse<IEnumerable<PlanoFianca>>.SuccessResponse(
                planos,
                "Planos obtidos com sucesso"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao obter planos disponíveis");
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse<object>.ErrorResponse("Erro interno do servidor", StatusCodes.Status500InternalServerError));
        }
    }

    /// <summary>
    /// Seleciona um plano para análise aprovada
    /// </summary>
    /// <param name="selecao">Dados da seleção do plano</param>
    /// <returns>Confirmação da seleção</returns>
    [HttpPost("selecionar-plano")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<bool>>> SelecionarPlano([FromBody] SelecaoPlanoDto selecao)
    {
        try
        {
            _logger.LogInformation("Selecionando plano {PlanoId} para análise {AnaliseId}",
                selecao.PlanoId, selecao.AnaliseScoreId);

            var sucesso = await _scoringService.SelecionarPlanoAsync(selecao);

            return Ok(ApiResponse<bool>.SuccessResponse(
                sucesso,
                sucesso ? "Plano selecionado com sucesso" : "Erro ao selecionar plano"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(ex.Message, StatusCodes.Status404NotFound));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResponse(
                "Operação inválida: " + ex.Message, StatusCodes.Status400BadRequest));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao selecionar plano para análise {AnaliseId}", selecao.AnaliseScoreId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse<object>.ErrorResponse("Erro interno do servidor", StatusCodes.Status500InternalServerError));
        }
    }

    /// <summary>
    /// Salva dados complementares do imóvel
    /// </summary>
    /// <param name="analiseId">ID da análise</param>
    /// <param name="dados">Dados complementares do imóvel</param>
    /// <returns>Confirmação do salvamento</returns>
    [HttpPost("analise/{analiseId}/dados-complementares")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<bool>>> SalvarDadosComplementares(
        long analiseId,
        [FromBody] DadosComplementaresImovel dados)
    {
        try
        {
            _logger.LogInformation("Salvando dados complementares para análise {AnaliseId}", analiseId);

            var sucesso = await _scoringService.SalvarDadosComplementaresAsync(analiseId, dados);

            return Ok(ApiResponse<bool>.SuccessResponse(
                sucesso,
                sucesso ? "Dados complementares salvos com sucesso" : "Erro ao salvar dados complementares"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(ex.Message, StatusCodes.Status404NotFound));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResponse(
                "Dados inválidos: " + ex.Message, StatusCodes.Status400BadRequest));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao salvar dados complementares para análise {AnaliseId}", analiseId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse<object>.ErrorResponse("Erro interno do servidor", StatusCodes.Status500InternalServerError));
        }
    }
}
