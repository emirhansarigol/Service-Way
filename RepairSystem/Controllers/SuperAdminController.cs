using Application.DTOs;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Application.Interfaces; 

namespace RepairSystem.Controllers;

[Authorize(Roles = "SuperAdmin")]
public class SuperAdminController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly AppDbContext _context;
    private readonly IMessageProducer _messageProducer;

    public SuperAdminController(UserManager<AppUser> userManager, AppDbContext context, IMessageProducer messageProducer)
    {
        _userManager = userManager;
        _context = context;
        _messageProducer = messageProducer;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var mechanics = await _userManager.GetUsersInRoleAsync("Mechanic");
        
        var mechanicIds = mechanics.Select(m => m.Id).ToList();
        var fullMechanics = await _context.Users
            .Include(u => u.Specialties)
            .Include(u => u.ServiceCity) // 🚀 YENİ: Şehir adını listede göstermek için dahil ettik
            .Where(u => mechanicIds.Contains(u.Id))
            .ToListAsync();

        return View(fullMechanics);
    }

    [HttpGet]
    public async Task<IActionResult> AddMechanic()
    {
        ViewBag.Categories = await _context.Categories.ToListAsync();
        ViewBag.Cities = await _context.Cities.OrderBy(c => c.Name).ToListAsync(); // 🚀 YENİ: Şehirleri veritabanından çekiyoruz
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> AddMechanic(AddMechanicDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _context.Categories.ToListAsync();
            ViewBag.Cities = await _context.Cities.OrderBy(c => c.Name).ToListAsync(); // 🚀 Hata olursa listeyi tekrar doldur
            return View(dto);
        }

        var mechanic = new AppUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            CompanyName = dto.CompanyName,
            ServiceCityId = dto.ServiceCityId, // 🚀 GÜNCELLENDİ: Artık metin değil ID (int) kaydediyoruz
            EmailConfirmed = true
        };

        var selectedCategories = await _context.Categories
            .Where(c => dto.SelectedCategoryIds.Contains(c.Id))
            .ToListAsync();

        foreach (var category in selectedCategories)
        {
            mechanic.Specialties.Add(category);
        }

        var result = await _userManager.CreateAsync(mechanic, dto.Password);
        
        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(mechanic, "Mechanic");
            TempData["SuccessMessage"] = $"{mechanic.FirstName} {mechanic.LastName} başarıyla sisteme eklendi!";
            return RedirectToAction("Index");
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError("", error.Description);
        }

        ViewBag.Categories = await _context.Categories.ToListAsync();
        ViewBag.Cities = await _context.Cities.OrderBy(c => c.Name).ToListAsync();
        return View(dto);
    }

    [HttpPost]
    public async Task<IActionResult> DeleteMechanic(string id)
    {
        var mechanic = await _userManager.FindByIdAsync(id);
        if (mechanic != null)
        {
            await _userManager.DeleteAsync(mechanic);
            TempData["SuccessMessage"] = "Usta sistemden başarıyla silindi.";
        }
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Categories()
    {
        var categories = await _context.Categories.ToListAsync();
        return View(categories);
    }

    [HttpPost]
    public async Task<IActionResult> AddCategory(string name, string description)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            var category = new Category { Name = name, Description = description };
            _context.Categories.Add(category);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"{name} kategorisi başarıyla eklendi!";
        }
        return RedirectToAction("Categories");
    }
    // 🚀 KATEGORİ GÜNCELLEME EKRANI (GET)
    [HttpGet]
    public async Task<IActionResult> EditCategory(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null) return NotFound();
        
        return View(category); 
    }

    // 🚀 KATEGORİ GÜNCELLEME İŞLEMİ (POST)
    [HttpPost]
    public async Task<IActionResult> EditCategory(int id, string name, string description)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(name))
        {
            category.Name = name;
            category.Description = description;
            
            _context.Categories.Update(category);
            await _context.SaveChangesAsync();
            
            TempData["SuccessMessage"] = $"{name} kategorisi başarıyla güncellendi!";
        }
        return RedirectToAction("Categories");
    }

    // 🚀 KATEGORİ SİLME İŞLEMİ (POST)
    [HttpPost]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        // Kategoriyi silmeden önce bağlı kayıtları kontrol ediyoruz (SQL patlamaması için)
        var category = await _context.Categories
            .Include(c => c.RepairRequests)
            .Include(c => c.Mechanics) // Ustalarla olan çoka-çok ilişki
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category != null)
        {
            if (category.RepairRequests.Any() || category.Mechanics.Any())
            {
                TempData["ErrorMessage"] = $"'{category.Name}' kategorisine bağlı ustalar veya arıza talepleri bulunduğu için silinemez!";
                return RedirectToAction("Categories");
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Kategori başarıyla silindi!";
        }
        return RedirectToAction("Categories");
    }

    [HttpGet]
    public async Task<IActionResult> MechanicReviews(string id)
    {
        var mechanic = await _context.Users
            .Include(u => u.Reviews)
            .FirstOrDefaultAsync(u => u.Id == id);
            
        if (mechanic == null) return NotFound();
        return View(mechanic);
    }

    [HttpGet]
    public async Task<IActionResult> SendMailToMechanic(string id)
    {
        var mechanic = await _userManager.FindByIdAsync(id);
        if (mechanic == null) return NotFound();

        ViewBag.MechanicName = $"{mechanic.FirstName} {mechanic.LastName}";
        var dto = new SendMailDto 
        { 
            MechanicId = mechanic.Id, 
            ToEmail = mechanic.Email 
        };
        return View(dto);
    }

    [HttpPost]
    public IActionResult SendMailToMechanic(SendMailDto dto)
    {
        if (!ModelState.IsValid) return View(dto);

        var emailMsg = new EmailNotificationDto
        {
            ToEmail = dto.ToEmail,
            Subject = dto.Subject,
            Body = dto.Body
        };
        _messageProducer.SendMessage(emailMsg, "email_queue");

        TempData["SuccessMessage"] = $"{dto.ToEmail} adresine e-posta başarıyla sıraya alındı!";
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> EditMechanic(string id)
    {
        var mechanic = await _context.Users
            .Include(u => u.Specialties)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (mechanic == null) return NotFound();

        var dto = new UpdateMechanicDto
        {
            Id = mechanic.Id,
            FirstName = mechanic.FirstName,
            LastName = mechanic.LastName,
            Email = mechanic.Email!,
            CompanyName = mechanic.CompanyName,
            ServiceCityId = mechanic.ServiceCityId ?? 0, // 🚀 GÜNCELLENDİ
            SelectedCategoryIds = mechanic.Specialties.Select(s => s.Id).ToList()
        };

        ViewBag.Categories = await _context.Categories.ToListAsync();
        ViewBag.Cities = await _context.Cities.OrderBy(c => c.Name).ToListAsync(); // 🚀 YENİ
        return View(dto);
    }

    [HttpPost]
    public async Task<IActionResult> EditMechanic(UpdateMechanicDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await _context.Categories.ToListAsync();
            ViewBag.Cities = await _context.Cities.OrderBy(c => c.Name).ToListAsync(); // 🚀 YENİ
            return View(dto);
        }

        var mechanic = await _context.Users
            .Include(u => u.Specialties)
            .FirstOrDefaultAsync(u => u.Id == dto.Id);

        if (mechanic == null) return NotFound();

        mechanic.FirstName = dto.FirstName;
        mechanic.LastName = dto.LastName;
        mechanic.Email = dto.Email;
        mechanic.UserName = dto.Email;
        mechanic.CompanyName = dto.CompanyName;
        mechanic.ServiceCityId = dto.ServiceCityId; // 🚀 GÜNCELLENDİ

        mechanic.Specialties.Clear();
        var newCategories = await _context.Categories
            .Where(c => dto.SelectedCategoryIds.Contains(c.Id))
            .ToListAsync();
            
        foreach (var category in newCategories)
        {
            mechanic.Specialties.Add(category);
        }

        await _userManager.UpdateAsync(mechanic);

        if (!string.IsNullOrWhiteSpace(dto.Password))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(mechanic);
            await _userManager.ResetPasswordAsync(mechanic, token, dto.Password);
        }

        TempData["SuccessMessage"] = $"{mechanic.FirstName} {mechanic.LastName} adlı ustanın bilgileri güncellendi!";
        return RedirectToAction("Index");
    }
}