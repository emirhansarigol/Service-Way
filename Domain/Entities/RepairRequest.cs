using Domain.Enums; // Enum'u kullanabilmek için ekledik

namespace Domain.Entities;

public class RepairRequest
{
    public int Id { get; set; }
    
    public string TrackingCode { get; set; } = Guid.NewGuid().ToString().Substring(0, 8).ToUpper();
    public string ContactPhone { get; set; } = string.Empty;
    public string? ContactEmail { get; set; }

    public string IssueDescription { get; set; } = string.Empty;
    
    // --- YENİ EKLENEN ADRES VE KONUM ALANLARI ---
    public int CityId { get; set; }
    public City City { get; set; } = null!;
    public string District { get; set; } = string.Empty;
    public string FullAddress { get; set; } = string.Empty; // Sadece onaylanan tamirci görecek!
    
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    
    public string? UserId { get; set; }
    public AppUser? User { get; set; }

    public string? AssignedMechanicId { get; set; } // Müşterinin seçtiği tamirci
    public AppUser? AssignedMechanic { get; set; }
    
    public RequestStatus Status { get; set; } = RequestStatus.Pending; // Varsayılan durum: Beklemede

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Bu talebe ait değerlendirme yapıldı mı? (Varsayılan: false)
    public bool IsReviewed { get; set; } = false;

    // --- ARTVOICE MESAJLAŞMA ALANLARI ---
    public string? ArtVoiceChannelId { get; set; }
    public string? ArtVoiceGuestUserId { get; set; }
    public string? ArtVoiceMechanicUserId { get; set; }
}
