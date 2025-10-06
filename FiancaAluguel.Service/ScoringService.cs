using FiancaAluguel.Models.Models.Scoring;
using FiancaAluguel.Models.DTOs.Scoring;
using FiancaAluguel.Repository;
using Microsoft.Extensions.Logging;


namespace FiancaAluguel.Service;

/// <summary>
/// Implementação do serviço de análise de score
/// </summary>
public class ScoringService : IScoringService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAssertivaService _assertivaService;
    private readonly ILogger<ScoringService> _logger;

    public ScoringService(
        IUnitOfWork unitOfWork,
        IAssertivaService assertivaService,
        ILogger<ScoringService> logger)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _assertivaService = assertivaService ?? throw new ArgumentNullException(nameof(assertivaService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Solicita análise de score para uma lista de requisitantes
    /// </summary>
    public async Task<ResultadoAnaliseScoreDto> SolicitarAnaliseScoreAsync(SolicitacaoAnaliseScoreDto solicitacao)
    {
        if (solicitacao == null)
            throw new ArgumentNullException(nameof(solicitacao));

        if (solicitacao.Requisitantes == null || !solicitacao.Requisitantes.Any())
            throw new ArgumentException("Pelo menos um requisitante deve ser informado");

        try
        {
            _logger.LogInformation("Iniciando análise de score para {TipoAnalise} com {Quantidade} requisitantes",
                solicitacao.TipoAnalise, solicitacao.Requisitantes.Count);

            // Criar análise de score
            var analise = new AnaliseScore
            {
                TipoAnalise = solicitacao.TipoAnalise,
                Requisitantes = new List<Requisitante>(),
                Status = StatusAprovacao.Pendente,
                DataAnalise = DateTime.UtcNow
            };

            // Adicionar requisitantes
            foreach (var reqDto in solicitacao.Requisitantes)
            {
                var requisitante = new Requisitante
                {
                    Nome = reqDto.Nome,
                    Tipo = reqDto.Tipo,
                    Cpf = reqDto.Cpf,
                    Cnpj = reqDto.Cnpj,
                    Email = reqDto.Email,
                    Telefone = reqDto.Telefone,
                    DataNascimento = reqDto.DataNascimento,
                    AnaliseScore = analise
                };

                analise.Requisitantes.Add(requisitante);
            }

            // Determinar score mínimo exigido
            analise.DeterminarScoreMinimoExigido();

            // Consultar scores na API da Assertiva
            await ConsultarScoresRequisitantesAsync(analise.Requisitantes);

            // Avaliar aprovação
            analise.AvaliarAprovacao();

            // Salvar no banco
            await _unitOfWork.AnalisesScore.AddAsync(analise);
            await _unitOfWork.SaveChangesAsync();

            // Recarregar para obter o ID gerado
            var analiseSalva = await _unitOfWork.AnalisesScore.GetByIdAsync(analise.Id);
            if (analiseSalva != null)
            {
                analise = analiseSalva;
            }

            _logger.LogInformation("Análise de score criada com ID {AnaliseId} e status {Status}",
                analise.Id, analise.Status);

            return MapearParaDto(analise);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao solicitar análise de score");
            throw new Exception($"Erro ao processar análise de score: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Consulta o resultado de uma análise de score
    /// </summary>
    public async Task<ResultadoAnaliseScoreDto?> ConsultarResultadoAnaliseAsync(long analiseId)
    {
        var analise = await _unitOfWork.AnalisesScore.GetByIdAsync(analiseId);
        if (analise == null)
            return null;

        return MapearParaDto(analise);
    }

    /// <summary>
    /// Adiciona mais requisitantes a uma análise existente
    /// </summary>
    public async Task<ResultadoAnaliseScoreDto> AdicionarRequisitantesAsync(long analiseId, List<RequisitanteDto> novosRequisitantes)
    {
        var analise = await _unitOfWork.AnalisesScore.GetByIdAsync(analiseId);
        if (analise == null)
            throw new KeyNotFoundException($"Análise de score com ID {analiseId} não encontrada");

        // Adicionar novos requisitantes
        foreach (var reqDto in novosRequisitantes)
        {
            var requisitante = new Requisitante
            {
                Nome = reqDto.Nome,
                Tipo = reqDto.Tipo,
                Cpf = reqDto.Cpf,
                Cnpj = reqDto.Cnpj,
                Email = reqDto.Email,
                Telefone = reqDto.Telefone,
                DataNascimento = reqDto.DataNascimento,
                AnaliseScoreId = analiseId
            };

            await _unitOfWork.Requisitantes.AddAsync(requisitante);
        }

        // Recalcular scores e aprovação
        await ConsultarScoresRequisitantesAsync(analise.Requisitantes);
        analise.AvaliarAprovacao();

        await _unitOfWork.SaveChangesAsync();

        return MapearParaDto(analise);
    }

    /// <summary>
    /// Seleciona um plano para análise aprovada
    /// </summary>
    public async Task<bool> SelecionarPlanoAsync(SelecaoPlanoDto selecao)
    {
        var analise = await _unitOfWork.AnalisesScore.GetByIdAsync(selecao.AnaliseScoreId);
        if (analise == null)
            throw new KeyNotFoundException($"Análise de score com ID {selecao.AnaliseScoreId} não encontrada");

        var plano = await _unitOfWork.PlanosFianca.GetByIdAsync(selecao.PlanoId);
        if (plano == null)
            throw new KeyNotFoundException($"Plano com ID {selecao.PlanoId} não encontrado");

        if (analise.Status != StatusAprovacao.Aprovado)
            throw new InvalidOperationException("Não é possível selecionar plano para análise não aprovada");

        analise.PlanoSelecionadoId = plano.Id;
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Obtém todos os planos disponíveis
    /// </summary>
    public async Task<List<PlanoFianca>> ObterPlanosDisponiveisAsync()
    {
        var planos = await _unitOfWork.PlanosFianca.GetAllAsync();
        return planos.ToList();
    }

    /// <summary>
    /// Salva dados complementares do imóvel
    /// </summary>
    public async Task<bool> SalvarDadosComplementaresAsync(long analiseId, DadosComplementaresImovel dados)
    {
        var analise = await _unitOfWork.AnalisesScore.GetByIdAsync(analiseId);
        if (analise == null)
            throw new KeyNotFoundException($"Análise de score com ID {analiseId} não encontrada");

        dados.AnaliseScoreId = analiseId;
        await _unitOfWork.DadosComplementares.AddAsync(dados);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Consulta scores na API da Assertiva para todos os requisitantes
    /// </summary>
    private async Task ConsultarScoresRequisitantesAsync(List<Requisitante> requisitantes)
    {
        foreach (var requisitante in requisitantes)
        {
            try
            {
                decimal? score = null;

                if (requisitante.Tipo == TipoRequisitante.PessoaFisica && !string.IsNullOrWhiteSpace(requisitante.Cpf))
                {
                    score = await _assertivaService.ConsultarScoreCpfAsync(requisitante.Cpf);
                }
                else if (requisitante.Tipo == TipoRequisitante.PessoaJuridica && !string.IsNullOrWhiteSpace(requisitante.Cnpj))
                {
                    score = await _assertivaService.ConsultarScoreCnpjAsync(requisitante.Cnpj);
                }

                requisitante.ScoreObtido = score;
                requisitante.DataConsultaScore = DateTime.UtcNow;

                _logger.LogInformation("Score consultado para {Nome}: {Score}",
                    requisitante.Nome, score ?? 0);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao consultar score para requisitante {Nome}", requisitante.Nome);
                // Continua com próximo requisitante mesmo se um falhar
            }
        }
    }

    /// <summary>
    /// Mapeia entidade para DTO de resultado
    /// </summary>
    private ResultadoAnaliseScoreDto MapearParaDto(AnaliseScore analise)
    {
        return new ResultadoAnaliseScoreDto
        {
            AnaliseId = analise.Id,
            TipoAnalise = analise.TipoAnalise,
            MediaScore = analise.MediaScore,
            ScoreMinimoExigido = analise.ScoreMinimoExigido,
            Status = analise.Status,
            Observacoes = analise.Observacoes,
            DataAnalise = analise.DataAnalise,
            PodeAdicionarMaisInquilinos = analise.TipoAnalise == TipoRequisitante.PessoaFisica &&
                                         analise.Status == StatusAprovacao.AguardandoMaisInquilinos,
            Requisitantes = analise.Requisitantes.Select(r => new RequisitanteResultadoDto
            {
                Id = r.Id,
                Nome = r.Nome,
                Tipo = r.Tipo,
                Documento = r.ObterDocumento(),
                ScoreObtido = r.ScoreObtido,
                DataConsultaScore = r.DataConsultaScore
            }).ToList()
        };
    }
}
