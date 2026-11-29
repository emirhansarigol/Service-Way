using System.ComponentModel.DataAnnotations;

namespace Application.DTOs;

public class SendMailDto
{
    public string MechanicId { get; set; } = string.Empty;
    
    public string ToEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Konu boş bırakılamaz.")]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mesaj boş bırakılamaz.")]
    public string Body { get; set; } = string.Empty;
}