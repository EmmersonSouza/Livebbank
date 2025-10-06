using System.ComponentModel.DataAnnotations;
using FiancaAluguel.Models.Models.Scoring;

namespace FiancaAluguel.Models.DTOs.Scoring;

/// <summary>
/// DTO para solicitar análise de score
/// </summary>
public class SolicitacaoAnaliseScoreDto
{
    [Required(ErrorMessage = "Tipo de análise é obrigatório")]
    public TipoRequisitante TipoAnalise { get; set; }

    [Required(ErrorMessage = "Pelo menos um requisitante é obrigatório")]
    [MinLength(1, ErrorMessage = "Pelo menos um requisitante é obrigatório")]
    public List<RequisitanteDto> Requisitantes { get; set; } = new();
}
