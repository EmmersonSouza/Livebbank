using System.ComponentModel.DataAnnotations;

namespace FiancaAluguel.Models.Models.Auth;

public class RegenerateApiKeyRequest
{
    [Required(ErrorMessage = "ClientId é obrigatório")]
    public string ClientId { get; set; } = string.Empty;

    [Required(ErrorMessage = "ClientSecret é obrigatório")]
    public string ClientSecret { get; set; } = string.Empty;
}
