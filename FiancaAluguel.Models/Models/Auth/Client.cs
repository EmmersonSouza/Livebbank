using System.ComponentModel.DataAnnotations;

namespace FiancaAluguel.Models.Models.Auth;

public class Client : BaseModel
{
    [Required]
    [MaxLength(100)]
    public string ClientId { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string ClientSecret { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? LastUsedAt { get; set; }
}
