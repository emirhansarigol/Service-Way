using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Domain.Entities
{
    public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<AppUser> Mechanics { get; set; } = new List<AppUser>();
    
    // Bu kategoriye açılmış tüm arıza talepleri (Bire-Çok ilişki)
    public ICollection<RepairRequest> RepairRequests { get; set; } = new List<RepairRequest>();
}
}