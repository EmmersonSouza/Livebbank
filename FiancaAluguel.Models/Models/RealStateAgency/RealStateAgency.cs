using System.ComponentModel.DataAnnotations.Schema;

public class RealStateAgency : BaseModel 
{
    // One-to-One relationships
    public long InformationId { get; set; }
    [ForeignKey(nameof(InformationId))]
    public RealStateAgencyInformation Information { get; set; }
    
    public long AddressId { get; set; }
    [ForeignKey(nameof(AddressId))]
    public RealStateAgencyAddress Address { get; set; }
    
    // One-to-Many relationship
    public ICollection<Employee>? Employees { get; set; } = new List<Employee>();
}