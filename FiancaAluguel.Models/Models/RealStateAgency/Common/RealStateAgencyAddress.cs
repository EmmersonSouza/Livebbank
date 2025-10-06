using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class RealStateAgencyAddress : BaseModel
{
    [Required]
    public string Street { get; set; }
    [Required]
    public string Number { get; set; }
    [Required]
    public string Complement { get; set; }
    [Required]  
    public string City { get; set; }
    [Required]
    public string State { get; set; }
    [Required]
    public string ZipCode { get; set; }
    [Required]
    public string Country { get; set; }
}