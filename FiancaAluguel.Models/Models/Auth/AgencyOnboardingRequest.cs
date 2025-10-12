using System.ComponentModel.DataAnnotations;

namespace FiancaAluguel.Models.Models.Auth;

/// <summary>
/// Request para onboarding completo de uma agência
/// Cria a agência + credenciais API em uma única chamada
/// </summary>
public class AgencyOnboardingRequest
{
    // Dados da Agência
    [Required(ErrorMessage = "Nome da agência é obrigatório")]
    [MaxLength(200)]
    public string AgencyName { get; set; } = string.Empty;

    [Required(ErrorMessage = "CNPJ é obrigatório")]
    [StringLength(14, MinimumLength = 14, ErrorMessage = "CNPJ deve ter 14 caracteres")]
    public string Cnpj { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email é obrigatório")]
    [EmailAddress(ErrorMessage = "Email inválido")]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefone é obrigatório")]
    [MaxLength(20)]
    public string Phone { get; set; } = string.Empty;

    // Endereço da Agência
    [Required(ErrorMessage = "CEP é obrigatório")]
    [MaxLength(8)]
    public string Cep { get; set; } = string.Empty;

    [Required(ErrorMessage = "Logradouro é obrigatório")]
    [MaxLength(200)]
    public string Logradouro { get; set; } = string.Empty;

    [Required(ErrorMessage = "Número é obrigatório")]
    [MaxLength(20)]
    public string Numero { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Complemento { get; set; }

    [Required(ErrorMessage = "Bairro é obrigatório")]
    [MaxLength(100)]
    public string Bairro { get; set; } = string.Empty;

    [Required(ErrorMessage = "Cidade é obrigatória")]
    [MaxLength(100)]
    public string Cidade { get; set; } = string.Empty;

    [Required(ErrorMessage = "Estado é obrigatório")]
    [StringLength(2, MinimumLength = 2, ErrorMessage = "UF deve ter 2 caracteres")]
    public string Uf { get; set; } = string.Empty;

    // ID externo (WordPress, outro sistema)
    [MaxLength(100)]
    public string? ExternalId { get; set; }

    // Dados do Client API (opcional)
    [MaxLength(200)]
    public string? ClientName { get; set; }

    [MaxLength(500)]
    public string? ClientDescription { get; set; }
}
