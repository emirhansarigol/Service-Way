namespace Domain.Entities;
using Domain.Enums;
public class Review
{
    public int Id { get; set; }
    
    // Hangi arıza talebi için bu yorum yapıldı?
    public int RepairRequestId { get; set; }
    public RepairRequest RepairRequest { get; set; } = null!;

    // Yorum kime (hangi tamirciye) yapıldı?
    public string MechanicId { get; set; } = string.Empty;
    public AppUser Mechanic { get; set; } = null!;
    public ReviewStatus Status { get; set; } = ReviewStatus.Pending;
    public int Rating { get; set; } // 1 ile 5 arası yıldız
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}