namespace Application.DTOs;

public class CreateRepairRequestDto
{
    public string ContactPhone { get; set; } = string.Empty;
    public string? ContactEmail { get; set; }
    public string IssueDescription { get; set; } = string.Empty;
    
    // YENİ EKLENEN ADRES ALANLARI
    public int CityId { get; set; }
    public string District { get; set; } = string.Empty;
    public string FullAddress { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}