using System.ComponentModel.DataAnnotations;

namespace FiancaAluguel.Models.DTOs.Scoring;

/// <summary>
/// DTO para seleção de plano e setup
/// </summary>
public class SelecaoPlanoDto
{
    [Required(ErrorMessage = "ID da análise é obrigatório")]
    public long AnaliseScoreId { get; set; }

    [Required(ErrorMessage = "ID do plano é obrigatório")]
    public long PlanoId { get; set; }

    [Required(ErrorMessage = "Valor do setup é obrigatório")]
    [Range(50, 500, ErrorMessage = "Valor do setup deve estar entre 50 e 500")]
    public decimal ValorSetup { get; set; }

    [Required(ErrorMessage = "Tipo de pagamento é obrigatório")]
    public string TipoPagamento { get; set; } = string.Empty; // "12x" ou "à vista"
}
