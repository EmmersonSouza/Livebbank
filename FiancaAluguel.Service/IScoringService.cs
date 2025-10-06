using FiancaAluguel.Models.Models.Scoring;
using FiancaAluguel.Models.DTOs.Scoring;

namespace FiancaAluguel.Service;

/// <summary>
/// Interface para o serviço de análise de score
/// </summary>
public interface IScoringService
{
    /// <summary>
    /// Solicita análise de score para uma lista de requisitantes
    /// </summary>
    Task<ResultadoAnaliseScoreDto> SolicitarAnaliseScoreAsync(SolicitacaoAnaliseScoreDto solicitacao);

    /// <summary>
    /// Consulta o resultado de uma análise de score
    /// </summary>
    Task<ResultadoAnaliseScoreDto?> ConsultarResultadoAnaliseAsync(long analiseId);

    /// <summary>
    /// Adiciona mais requisitantes a uma análise existente
    /// </summary>
    Task<ResultadoAnaliseScoreDto> AdicionarRequisitantesAsync(long analiseId, List<RequisitanteDto> novosRequisitantes);

    /// <summary>
    /// Seleciona um plano para análise aprovada
    /// </summary>
    Task<bool> SelecionarPlanoAsync(SelecaoPlanoDto selecao);

    /// <summary>
    /// Obtém todos os planos disponíveis
    /// </summary>
    Task<List<PlanoFianca>> ObterPlanosDisponiveisAsync();

    /// <summary>
    /// Salva dados complementares do imóvel
    /// </summary>
    Task<bool> SalvarDadosComplementaresAsync(long analiseId, DadosComplementaresImovel dados);
}
