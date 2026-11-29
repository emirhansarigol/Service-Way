namespace Domain.Entities;

public class City
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    
    
    public ICollection<AppUser> Mechanics { get; set; } = new List<AppUser>();
    public ICollection<RepairRequest> RepairRequests { get; set; } = new List<RepairRequest>();
}