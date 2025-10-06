using System.ComponentModel.DataAnnotations.Schema;

public class Employee : BaseModel
{
    // One-to-One relationship with EmployeeContact
    public long ContactId { get; set; }
    [ForeignKey(nameof(ContactId))]
    public EmployeeContact Contact { get; set; }
    
    // Many-to-One relationship with RealStateAgency
    public long? RealStateAgencyId { get; set; }
    [ForeignKey(nameof(RealStateAgencyId))]
    public RealStateAgency? RealStateAgency { get; set; }
}
