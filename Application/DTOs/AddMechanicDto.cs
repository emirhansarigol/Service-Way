using System.ComponentModel.DataAnnotations;

namespace Application.DTOs;

public class AddMechanicDto
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-Posta zorunludur.")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şirket Adı zorunludur.")]
    public string CompanyName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hizmet Şehri zorunludur.")]
    public int ServiceCityId { get; set; }

    // Ustanın uzmanlık alanları (Birden fazla kategori seçebilir)
    [Required(ErrorMessage = "En az bir uzmanlık alanı seçilmelidir.")]
    public List<int> SelectedCategoryIds { get; set; } = new List<int>();
}