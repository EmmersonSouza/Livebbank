namespace FiancaAluguel.Models.Models.Clicksign;

public class Envelope
{
    public long Id { get; set; }
    public string? EnvelopeId { get; set; }
    public string Status { get; set; } = "Draft";
    public string? DocumentId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}


