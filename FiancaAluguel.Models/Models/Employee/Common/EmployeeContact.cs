using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class EmployeeContact : BaseModel
{
    [Required]
    public string Name { get; set; }
    [Required]
    public string Email { get; set; }
    [Required]
    public string Phone { get; set; }
    public string? Position {get;set;} = null;
    
    // CRECI (Conselho Regional de Corretores de Imóveis) - Brazilian real estate license
    [MaxLength(20)]
    public string? Creci { get; set; }
}