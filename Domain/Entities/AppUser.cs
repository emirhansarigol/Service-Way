using Microsoft.AspNetCore.Identity;

namespace Domain.Entities;

public class AppUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    
    public string? CompanyName { get; set; } 
    public string? TaxNumber { get; set; }

    public int? ServiceCityId { get; set; } 
    public City? ServiceCity { get; set; }
    public string? ServiceDistrict { get; set; } // Hangi ilçede hizmet veriyor?
    public double AverageRating { get; set; } = 0; // Ortalama Puanı (Örn: 4.8)
    public int TotalReviews { get; set; } = 0; // Toplam Değerlendirme Sayısı

    // Ustanın uzmanlık alanı (Category tablosundaki Id ile eşleşecek)
    public ICollection<Category> Specialties { get; set; } = new List<Category>();    
    public ICollection<RepairRequest> RepairRequests { get; set; } = new List<RepairRequest>();
    
    // Tamircinin aldığı yorumlar
    public ICollection<Review> Reviews{ get; set; } = new List<Review>();
}