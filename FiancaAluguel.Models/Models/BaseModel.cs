using System.ComponentModel.DataAnnotations;

public class BaseModel
{
     public BaseModel()
    {
        UniqueId = Guid.NewGuid();
        CreatedAt = DateTime.Now;
        UpdatedAt = null;
        DeletedAt = null;
        IsDeleted = false;
    }

    [Key]
    public long Id { get; set; }
    public Guid UniqueId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; } = null;
    public DateTime? DeletedAt { get; set; } = null;
    public bool IsDeleted { get; set;} = false;
   
}