using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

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

    // Foreign key for Real State Agency (required)
    [Required]
    public long RealStateAgencyId { get; set; }
    [ForeignKey(nameof(RealStateAgencyId))]
    public RealStateAgency? RealStateAgency { get; set; }

    // API Key for easy single-key authentication
    [MaxLength(100)]
    public string? ApiKey { get; set; }
}
