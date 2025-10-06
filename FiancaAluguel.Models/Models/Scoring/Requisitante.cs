using System.ComponentModel.DataAnnotations;

namespace FiancaAluguel.Models.Models.Scoring;

/// <summary>
/// Representa um requisitante (inquilino) para análise de score
/// </summary>
public class Requisitante : BaseModel
{
    [Required(ErrorMessage = "Nome é obrigatório")]
    [MaxLength(200)]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tipo de requisitante é obrigatório")]
    public TipoRequisitante Tipo { get; set; }

    /// <summary>
    /// CPF para pessoa física
    /// </summary>
    [MaxLength(14)]
    public string? Cpf { get; set; }

    /// <summary>
    /// CNPJ para pessoa jurídica
    /// </summary>
    [MaxLength(18)]
    public string? Cnpj { get; set; }

    [MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(20)]
    public string? Telefone { get; set; }

    public DateTime? DataNascimento { get; set; }

    /// <summary>
    /// Score retornado pela API da Assertiva
    /// </summary>
    public decimal? ScoreObtido { get; set; }

    /// <summary>
    /// Data da consulta do score
    /// </summary>
    public DateTime? DataConsultaScore { get; set; }

    /// <summary>
    /// ID da análise de score à qual este requisitante pertence
    /// </summary>
    public long? AnaliseScoreId { get; set; }

    /// <summary>
    /// Navegação para a análise de score
    /// </summary>
    public AnaliseScore? AnaliseScore { get; set; }

    /// <summary>
    /// Valida se o documento (CPF ou CNPJ) está preenchido conforme o tipo
    /// </summary>
    public bool DocumentoValido()
    {
        return Tipo switch
        {
            TipoRequisitante.PessoaFisica => !string.IsNullOrWhiteSpace(Cpf),
            TipoRequisitante.PessoaJuridica => !string.IsNullOrWhiteSpace(Cnpj),
            _ => false
        };
    }

    /// <summary>
    /// Retorna o documento (CPF ou CNPJ) conforme o tipo
    /// </summary>
    public string? ObterDocumento()
    {
        return Tipo == TipoRequisitante.PessoaFisica ? Cpf : Cnpj;
    }
}
