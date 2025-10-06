using System.ComponentModel.DataAnnotations;
using FiancaAluguel.Models.Models.Scoring;

namespace FiancaAluguel.Models.DTOs.Scoring;

/// <summary>
/// DTO para criação/atualização de requisitante
/// </summary>
public class RequisitanteDto
{
    [Required(ErrorMessage = "Nome é obrigatório")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tipo de requisitante é obrigatório")]
    public TipoRequisitante Tipo { get; set; }

    public string? Cpf { get; set; }
    public string? Cnpj { get; set; }
    public string? Email { get; set; }
    public string? Telefone { get; set; }
    public DateTime? DataNascimento { get; set; }
}
