using System.ComponentModel.DataAnnotations;

namespace FiancaAluguel.Models.Models.Scoring;

/// <summary>
/// Representa um plano de fiança de aluguel
/// </summary>
public class PlanoFianca : BaseModel
{
    [Required]
    public TipoPlano Tipo { get; set; }

    [Required]
    [MaxLength(100)]
    public string Nome { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Descricao { get; set; }

    /// <summary>
    /// Taxa percentual do plano (ex: 8.5 para 8.5%)
    /// </summary>
    [Required]
    public decimal TaxaPercentual { get; set; }

    /// <summary>
    /// Custo de saída em número de aluguéis (ex: 4 para 4x o aluguel)
    /// </summary>
    [Required]
    public int CustoSaidaMultiplicador { get; set; }

    /// <summary>
    /// Cobertura em número de aluguéis (ex: 40 para 40x o aluguel)
    /// </summary>
    [Required]
    public int CoberturaMultiplicador { get; set; }

    /// <summary>
    /// Número de parcelas (12x ou à vista)
    /// </summary>
    [Required]
    public int NumeroParcelas { get; set; }

    /// <summary>
    /// Indica se o plano está ativo
    /// </summary>
    public bool Ativo { get; set; } = true;

    /// <summary>
    /// Calcula o custo total do plano baseado no valor do aluguel
    /// </summary>
    public decimal CalcularCustoTotal(decimal valorAluguel)
    {
        return valorAluguel * (TaxaPercentual / 100);
    }

    /// <summary>
    /// Calcula o custo de saída baseado no valor do aluguel
    /// </summary>
    public decimal CalcularCustoSaida(decimal valorAluguel)
    {
        return valorAluguel * CustoSaidaMultiplicador;
    }

    /// <summary>
    /// Calcula a cobertura total baseado no valor do aluguel
    /// </summary>
    public decimal CalcularCobertura(decimal valorAluguel)
    {
        return valorAluguel * CoberturaMultiplicador;
    }

    /// <summary>
    /// Retorna a descrição completa do plano
    /// </summary>
    public string ObterDescricaoCompleta()
    {
        return $"{Nome} - Taxa de {TaxaPercentual}%, custo de saída {CustoSaidaMultiplicador}x e cobertura de {CoberturaMultiplicador}x - {NumeroParcelas}x ou à vista";
    }
}
