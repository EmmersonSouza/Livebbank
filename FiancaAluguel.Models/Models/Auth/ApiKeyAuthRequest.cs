using System.ComponentModel.DataAnnotations;

namespace FiancaAluguel.Models.Models.Auth;

public class ApiKeyAuthRequest
{
    [Required(ErrorMessage = "ApiKey é obrigatória")]
    public string ApiKey { get; set; } = string.Empty;
}
