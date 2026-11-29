using System.ComponentModel.DataAnnotations;

namespace Application.DTOs;

public class UpdateMechanicDto
{
    public string Id { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ad zorunludur.")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-Posta zorunludur.")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    // Şifre boş bırakılırsa eski şifre geçerli kalacak
    public string? Password { get; set; } 

    [Required(ErrorMessage = "Şirket Adı zorunludur.")]
    public string CompanyName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hizmet Şehri zorunludur.")]
    public int ServiceCityId { get; set; }
    public List<int> SelectedCategoryIds { get; set; } = new List<int>();
}