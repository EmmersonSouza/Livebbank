using FiancaAluguel.Models.Models.Scoring;

namespace FiancaAluguel.Models.DTOs.Scoring;

/// <summary>
/// DTO para retornar resultado da análise de score
/// </summary>
public class ResultadoAnaliseScoreDto
{
    public long AnaliseId { get; set; }
    public TipoRequisitante TipoAnalise { get; set; }
    public decimal? MediaScore { get; set; }
    public int ScoreMinimoExigido { get; set; }
    public StatusAprovacao Status { get; set; }
    public string? Observacoes { get; set; }
    public DateTime DataAnalise { get; set; }
    public List<RequisitanteResultadoDto> Requisitantes { get; set; } = new();
    public bool PodeAdicionarMaisInquilinos { get; set; }
}

public class RequisitanteResultadoDto
{
    public long Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public TipoRequisitante Tipo { get; set; }
    public string? Documento { get; set; }
    public decimal? ScoreObtido { get; set; }
    public DateTime? DataConsultaScore { get; set; }
}
