using FiancaAluguel.Models.DTOs.Scoring;
using FiancaAluguel.Models.Models.Scoring;
using FiancaAluguel.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using Livebbank.API.Controllers;
using FiancaAluguel.Common.Models;

namespace FiancaAluguel.Test.Controllers;

/// <summary>
/// Testes unitários para ScoringController
/// </summary>
public class ScoringControllerTests
{
    private readonly Mock<IScoringService> _mockScoringService;
    private readonly Mock<ILogger<ScoringController>> _mockLogger;
    private readonly ScoringController _controller;

    public ScoringControllerTests()
    {
        _mockScoringService = new Mock<IScoringService>();
        _mockLogger = new Mock<ILogger<ScoringController>>();
        _controller = new ScoringController(_mockScoringService.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task SolicitarAnaliseScore_ValidRequest_ReturnsOk()
    {
        // Arrange
        var solicitacao = CreateValidSolicitacaoAnalise();
        var resultadoEsperado = CreateResultadoAnalise();

        _mockScoringService.Setup(s => s.SolicitarAnaliseScoreAsync(solicitacao))
            .ReturnsAsync(resultadoEsperado);

        // Act
        var result = await _controller.SolicitarAnaliseScore(solicitacao);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<ResultadoAnaliseScoreDto>>>(result);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<ResultadoAnaliseScoreDto>>(okResult.Value);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("Análise de score realizada com sucesso", response.Message);
        Assert.Equal(resultadoEsperado.AnaliseId, response.Data.AnaliseId);
    }

    [Fact]
    public async Task SolicitarAnaliseScore_InvalidRequest_ReturnsBadRequest()
    {
        // Arrange
        var solicitacao = new SolicitacaoAnaliseScoreDto
        {
            TipoAnalise = TipoRequisitante.PessoaFisica,
            Requisitantes = new List<RequisitanteDto>() // Lista vazia
        };

        // O controller não valida lista vazia, mas o serviço sim
        _mockScoringService.Setup(s => s.SolicitarAnaliseScoreAsync(It.IsAny<SolicitacaoAnaliseScoreDto>()))
            .ThrowsAsync(new ArgumentException("Pelo menos um requisitante deve ser informado"));

        // Act
        var result = await _controller.SolicitarAnaliseScore(solicitacao);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<ResultadoAnaliseScoreDto>>>(result);
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<object>>(badRequestResult.Value);

        Assert.False(response.Success);
        Assert.Equal(400, response.StatusCode);
        Assert.Contains("Dados inválidos", response.Message);
    }

    [Fact]
    public async Task ConsultarAnaliseScore_ExistingAnalysis_ReturnsOk()
    {
        // Arrange
        var analiseId = 1L;
        var resultadoEsperado = CreateResultadoAnalise();

        _mockScoringService.Setup(s => s.ConsultarResultadoAnaliseAsync(analiseId))
            .ReturnsAsync(resultadoEsperado);

        // Act
        var result = await _controller.ConsultarAnaliseScore(analiseId);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<ResultadoAnaliseScoreDto>>>(result);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<ResultadoAnaliseScoreDto>>(okResult.Value);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal(resultadoEsperado.AnaliseId, response.Data.AnaliseId);
    }

    [Fact]
    public async Task ConsultarAnaliseScore_NonExistingAnalysis_ReturnsNotFound()
    {
        // Arrange
        var analiseId = 999L;

        _mockScoringService.Setup(s => s.ConsultarResultadoAnaliseAsync(analiseId))
            .ReturnsAsync((ResultadoAnaliseScoreDto?)null);

        // Act
        var result = await _controller.ConsultarAnaliseScore(analiseId);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<ResultadoAnaliseScoreDto>>>(result);
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<object>>(notFoundResult.Value);

        Assert.False(response.Success);
        Assert.Equal(404, response.StatusCode);
        Assert.Equal("Análise de score não encontrada", response.Message);
    }

    [Fact]
    public async Task ObterPlanosDisponiveis_ValidRequest_ReturnsOk()
    {
        // Arrange
        var planosEsperados = new List<PlanoFianca>
        {
            CreatePlanoSilver(),
            CreatePlanoGold(),
            CreatePlanoBlack(),
            CreatePlanoDiamond()
        };

        _mockScoringService.Setup(s => s.ObterPlanosDisponiveisAsync())
            .ReturnsAsync(planosEsperados);

        // Act
        var result = await _controller.ObterPlanosDisponiveis();

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<IEnumerable<PlanoFianca>>>>(result);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<IEnumerable<PlanoFianca>>>(okResult.Value);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal(4, response.Data.Count());
    }

    [Fact]
    public async Task SelecionarPlano_ValidRequest_ReturnsOk()
    {
        // Arrange
        var selecao = new SelecaoPlanoDto
        {
            AnaliseScoreId = 1,
            PlanoId = 1,
            ValorSetup = 100,
            TipoPagamento = "12x"
        };

        _mockScoringService.Setup(s => s.SelecionarPlanoAsync(selecao))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.SelecionarPlano(selecao);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<bool>>>(result);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<bool>>(okResult.Value);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.True(response.Data);
    }

    [Fact]
    public async Task SelecionarPlano_NonApprovedAnalysis_ReturnsBadRequest()
    {
        // Arrange
        var selecao = new SelecaoPlanoDto
        {
            AnaliseScoreId = 1,
            PlanoId = 1,
            ValorSetup = 100,
            TipoPagamento = "12x"
        };

        _mockScoringService.Setup(s => s.SelecionarPlanoAsync(selecao))
            .ThrowsAsync(new InvalidOperationException("Não é possível selecionar plano para análise não aprovada"));

        // Act
        var result = await _controller.SelecionarPlano(selecao);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<bool>>>(result);
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<object>>(badRequestResult.Value);

        Assert.False(response.Success);
        Assert.Equal(400, response.StatusCode);
        Assert.Contains("Operação inválida", response.Message);
    }

    // Métodos auxiliares para criar dados de teste

    private SolicitacaoAnaliseScoreDto CreateValidSolicitacaoAnalise()
    {
        return new SolicitacaoAnaliseScoreDto
        {
            TipoAnalise = TipoRequisitante.PessoaFisica,
            Requisitantes = new List<RequisitanteDto>
            {
                new RequisitanteDto
                {
                    Nome = "João Silva",
                    Tipo = TipoRequisitante.PessoaFisica,
                    Cpf = "12345678901",
                    Email = "joao@email.com",
                    Telefone = "11999999999",
                    DataNascimento = new DateTime(1980, 1, 1)
                }
            }
        };
    }

    private ResultadoAnaliseScoreDto CreateResultadoAnalise()
    {
        return new ResultadoAnaliseScoreDto
        {
            AnaliseId = 1,
            TipoAnalise = TipoRequisitante.PessoaFisica,
            MediaScore = 650,
            ScoreMinimoExigido = 600,
            Status = StatusAprovacao.Aprovado,
            Observacoes = "Aprovado com média de score 650",
            DataAnalise = DateTime.UtcNow,
            PodeAdicionarMaisInquilinos = false,
            Requisitantes = new List<RequisitanteResultadoDto>
            {
                new RequisitanteResultadoDto
                {
                    Id = 1,
                    Nome = "João Silva",
                    Tipo = TipoRequisitante.PessoaFisica,
                    Documento = "12345678901",
                    ScoreObtido = 650m,
                    DataConsultaScore = DateTime.UtcNow
                }
            }
        };
    }

    private PlanoFianca CreatePlanoSilver()
    {
        return new PlanoFianca
        {
            Id = 1,
            Tipo = TipoPlano.Silver,
            Nome = "Plano Silver",
            Descricao = "Plano básico de fiança",
            TaxaPercentual = 8.5m,
            CustoSaidaMultiplicador = 4,
            CoberturaMultiplicador = 40,
            NumeroParcelas = 12,
            Ativo = true
        };
    }

    private PlanoFianca CreatePlanoGold()
    {
        return new PlanoFianca
        {
            Id = 2,
            Tipo = TipoPlano.Gold,
            Nome = "Plano Gold",
            Descricao = "Plano intermediário de fiança",
            TaxaPercentual = 7.5m,
            CustoSaidaMultiplicador = 3,
            CoberturaMultiplicador = 50,
            NumeroParcelas = 12,
            Ativo = true
        };
    }

    private PlanoFianca CreatePlanoBlack()
    {
        return new PlanoFianca
        {
            Id = 3,
            Tipo = TipoPlano.Black,
            Nome = "Plano Black",
            Descricao = "Plano avançado de fiança",
            TaxaPercentual = 6.5m,
            CustoSaidaMultiplicador = 2,
            CoberturaMultiplicador = 60,
            NumeroParcelas = 12,
            Ativo = true
        };
    }

    private PlanoFianca CreatePlanoDiamond()
    {
        return new PlanoFianca
        {
            Id = 4,
            Tipo = TipoPlano.Diamond,
            Nome = "Plano Diamond",
            Descricao = "Plano premium de fiança",
            TaxaPercentual = 5.5m,
            CustoSaidaMultiplicador = 1,
            CoberturaMultiplicador = 80,
            NumeroParcelas = 12,
            Ativo = true
        };
    }
}
