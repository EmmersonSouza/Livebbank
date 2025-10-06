using System.ComponentModel.DataAnnotations;

namespace FiancaAluguel.Models.Models.Scoring;

/// <summary>
/// Representa uma análise de score completa
/// </summary>
public class AnaliseScore : BaseModel
{
    [Required]
    public TipoRequisitante TipoAnalise { get; set; }

    /// <summary>
    /// Lista de requisitantes analisados
    /// </summary>
    public List<Requisitante> Requisitantes { get; set; } = new();

    /// <summary>
    /// Média dos scores obtidos
    /// </summary>
    public decimal? MediaScore { get; set; }

    /// <summary>
    /// Score mínimo exigido para aprovação
    /// </summary>
    public int ScoreMinimoExigido { get; set; }

    /// <summary>
    /// Status da aprovação
    /// </summary>
    public StatusAprovacao Status { get; set; } = StatusAprovacao.Pendente;

    [MaxLength(500)]
    public string? Observacoes { get; set; }

    /// <summary>
    /// Data da análise
    /// </summary>
    public DateTime DataAnalise { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// ID do plano selecionado (se aprovado)
    /// </summary>
    public long? PlanoSelecionadoId { get; set; }

    /// <summary>
    /// Navegação para o plano selecionado
    /// </summary>
    public PlanoFianca? PlanoSelecionado { get; set; }

    /// <summary>
    /// ID dos dados complementares do imóvel
    /// </summary>
    public long? DadosComplementaresId { get; set; }

    /// <summary>
    /// Navegação para dados complementares
    /// </summary>
    public DadosComplementaresImovel? DadosComplementares { get; set; }

    /// <summary>
    /// Calcula a média dos scores dos requisitantes
    /// </summary>
    public void CalcularMediaScore()
    {
        if (Requisitantes == null || !Requisitantes.Any())
        {
            MediaScore = null;
            return;
        }

        var scoresValidos = Requisitantes
            .Where(r => r.ScoreObtido.HasValue)
            .Select(r => r.ScoreObtido!.Value)
            .ToList();

        if (scoresValidos.Any())
        {
            MediaScore = scoresValidos.Average();
        }
    }

    /// <summary>
    /// Determina o score mínimo exigido baseado no tipo de análise
    /// </summary>
    public void DeterminarScoreMinimoExigido()
    {
        ScoreMinimoExigido = TipoAnalise switch
        {
            TipoRequisitante.PessoaFisica => 600,
            TipoRequisitante.PessoaJuridica => 700,
            _ => 600
        };
    }

    /// <summary>
    /// Avalia se a análise foi aprovada
    /// </summary>
    public void AvaliarAprovacao()
    {
        CalcularMediaScore();
        DeterminarScoreMinimoExigido();

        if (!MediaScore.HasValue)
        {
            Status = StatusAprovacao.Pendente;
            Observacoes = "Nenhum score foi obtido ainda.";
            return;
        }

        if (MediaScore >= ScoreMinimoExigido)
        {
            Status = StatusAprovacao.Aprovado;
            Observacoes = $"Aprovado com média de score {MediaScore:F2}";
        }
        else
        {
            if (TipoAnalise == TipoRequisitante.PessoaFisica && Requisitantes.Count == 1)
            {
                Status = StatusAprovacao.AguardandoMaisInquilinos;
                Observacoes = $"Score individual ({MediaScore:F2}) abaixo do mínimo ({ScoreMinimoExigido}). Adicione mais inquilinos para atingir a média necessária.";
            }
            else
            {
                Status = StatusAprovacao.Reprovado;
                Observacoes = $"Reprovado. Média de score ({MediaScore:F2}) abaixo do mínimo exigido ({ScoreMinimoExigido}).";
            }
        }
    }
}
