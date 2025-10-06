using System.ComponentModel.DataAnnotations;

namespace FiancaAluguel.Models.Models.Scoring;

/// <summary>
/// Dados complementares do imóvel a ser alugado
/// </summary>
public class DadosComplementaresImovel : BaseModel
{
    [Required(ErrorMessage = "Endereço do imóvel é obrigatório")]
    [MaxLength(300)]
    public string Endereco { get; set; } = string.Empty;

    [Required(ErrorMessage = "CEP é obrigatório")]
    [MaxLength(10)]
    public string Cep { get; set; } = string.Empty;

    [Required(ErrorMessage = "Bairro é obrigatório")]
    [MaxLength(100)]
    public string Bairro { get; set; } = string.Empty;

    [Required(ErrorMessage = "Estado é obrigatório")]
    [MaxLength(2)]
    public string Estado { get; set; } = string.Empty;

    [Required(ErrorMessage = "Cidade é obrigatória")]
    [MaxLength(100)]
    public string Cidade { get; set; } = string.Empty;

    [Required(ErrorMessage = "Número é obrigatório")]
    [MaxLength(20)]
    public string Numero { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Complemento { get; set; }

    [Required]
    public TipoImovel TipoImovel { get; set; }

    /// <summary>
    /// Valor do aluguel mensal
    /// </summary>
    [Required(ErrorMessage = "Valor do aluguel é obrigatório")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Valor do aluguel deve ser maior que zero")]
    public decimal ValorAluguel { get; set; }

    /// <summary>
    /// Valor da taxa de setup selecionada
    /// </summary>
    public decimal? ValorSetup { get; set; }

    /// <summary>
    /// Tipo de pagamento selecionado (12x ou à vista)
    /// </summary>
    [MaxLength(50)]
    public string? TipoPagamento { get; set; }

    // Dados do Inquilino (Pagador)
    [Required(ErrorMessage = "Nome do inquilino é obrigatório")]
    [MaxLength(200)]
    public string NomeInquilino { get; set; } = string.Empty;

    [Required(ErrorMessage = "CPF do inquilino é obrigatório")]
    [MaxLength(14)]
    public string CpfInquilino { get; set; } = string.Empty;

    public DateTime? DataNascimentoInquilino { get; set; }

    [MaxLength(100)]
    public string? EmailInquilino { get; set; }

    [MaxLength(20)]
    public string? TelefoneInquilino { get; set; }

    // Dados do Segundo Inquilino (Opcional)
    [MaxLength(200)]
    public string? NomeSegundoInquilino { get; set; }

    [MaxLength(14)]
    public string? CpfSegundoInquilino { get; set; }

    public DateTime? DataNascimentoSegundoInquilino { get; set; }

    [MaxLength(100)]
    public string? EmailSegundoInquilino { get; set; }

    [MaxLength(20)]
    public string? TelefoneSegundoInquilino { get; set; }

    [MaxLength(500)]
    public string? Observacoes { get; set; }

    /// <summary>
    /// Documentos anexados (separados por vírgula)
    /// </summary>
    [MaxLength(1000)]
    public string? DocumentosAnexados { get; set; }

    /// <summary>
    /// ID da análise de score relacionada
    /// </summary>
    public long? AnaliseScoreId { get; set; }

    /// <summary>
    /// Navegação para análise de score
    /// </summary>
    public AnaliseScore? AnaliseScore { get; set; }

    /// <summary>
    /// Retorna o endereço completo formatado
    /// </summary>
    public string ObterEnderecoCompleto()
    {
        var endereco = $"{Endereco}, {Numero}";
        if (!string.IsNullOrWhiteSpace(Complemento))
        {
            endereco += $" - {Complemento}";
        }
        endereco += $" - {Bairro}, {Cidade}/{Estado} - CEP: {Cep}";
        return endereco;
    }
}
