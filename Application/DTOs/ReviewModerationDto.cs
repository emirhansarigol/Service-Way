using Domain.Enums;

namespace Application.DTOs;

public class ReviewModerationDto
{
    public int Id { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public ReviewStatus Status { get; set; }
    public string MechanicName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string TrackingCode { get; set; } = string.Empty;
    public string IssueDescription { get; set; } = string.Empty;
}