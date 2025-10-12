using System.ComponentModel.DataAnnotations;

namespace FiancaAluguel.Models.Models.Auth;

public class RegisterClientRequest
{
    [Required(ErrorMessage = "Nome é obrigatório")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "ID da imobiliária é obrigatório")]
    public long RealStateAgencyId { get; set; }
}
