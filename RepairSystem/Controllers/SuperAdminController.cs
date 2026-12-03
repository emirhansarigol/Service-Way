using Application.DTOs;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Application.Interfaces; 
using Domain.Enums;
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
            .Include(u => u.ServiceCity) // YENİ: Şehir adını listede göstermek için dahil ettik
            .Where(u => mechanicIds.Contains(u.Id))
            .AsNoTracking()
            .ToListAsync();
            
        ViewBag.PendingReviewCount = await _context.Reviews.CountAsync(r => r.Status == ReviewStatus.Pending);

        return View(fullMechanics);
    }

    [HttpGet]
    public async Task<IActionResult> AddMechanic()
    {
        ViewBag.Categories = await _context.Categories.AsNoTracking().ToListAsync();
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
        var categories = await _context.Categories.AsNoTracking().ToListAsync();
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
        var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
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
        // 1. Önce sadece kategorinin kendisini getir (hiçbir Include yok, sadece 1 satır)
        var category = await _context.Categories.FindAsync(id);

        if (category != null)
        {
            // 2. Talepleri ve ustaları RAM'e ÇEKMEDEN, doğrudan SQL'de EXISTS ile sor
            var hasDependencies = await _context.Categories
                .Where(c => c.Id == id)
                .AnyAsync(c => c.RepairRequests.Any() || c.Mechanics.Any());

            if (hasDependencies)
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
            .AsNoTracking()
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
            .AsNoTracking()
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
    [HttpGet]
public async Task<IActionResult> Reviews(ReviewStatus status = ReviewStatus.Pending)
{
    var reviews = await (
        from r in _context.Reviews
        join m in _context.Users on r.MechanicId equals m.Id
        join req in _context.RepairRequests on r.RepairRequestId equals req.Id
        where r.Status == status
        orderby r.CreatedAt descending
        select new ReviewModerationDto
        {
            Id = r.Id,
            Rating = r.Rating,
            Comment = r.Comment,
            CreatedAt = r.CreatedAt,
            Status = r.Status,
            MechanicName = m.FirstName + " " + m.LastName,
            CompanyName = m.CompanyName ?? "",
            TrackingCode = req.TrackingCode,
            IssueDescription = req.IssueDescription
        }
    ).ToListAsync();

    ViewBag.CurrentStatus = status;
    ViewBag.PendingCount = await _context.Reviews.CountAsync(r => r.Status == ReviewStatus.Pending);
    ViewBag.ApprovedCount = await _context.Reviews.CountAsync(r => r.Status == ReviewStatus.Approved);
    ViewBag.RejectedCount = await _context.Reviews.CountAsync(r => r.Status == ReviewStatus.Rejected);

    return View(reviews);
}

[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> ApproveReview(int id, ReviewStatus returnStatus = ReviewStatus.Pending)
{
    var review = await _context.Reviews.FindAsync(id);
    if (review == null) return NotFound();

    review.Status = ReviewStatus.Approved;
    await _context.SaveChangesAsync();

    await RecalculateMechanicRatingAsync(review.MechanicId);

    TempData["SuccessMessage"] = "Değerlendirme onaylandı ve yayına alındı.";
    return RedirectToAction(nameof(Reviews), new { status = returnStatus });
}

[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> RejectReview(int id, ReviewStatus returnStatus = ReviewStatus.Pending)
{
    var review = await _context.Reviews.FindAsync(id);
    if (review == null) return NotFound();

    var wasApproved = review.Status == ReviewStatus.Approved;

    // Silinmiyor, sadece gizleniyor
    review.Status = ReviewStatus.Rejected;
    await _context.SaveChangesAsync();

    // Eğer daha önce yayında olan bir yorum gizlendiyse puanı yeniden hesapla
    if (wasApproved)
    {
        await RecalculateMechanicRatingAsync(review.MechanicId);
    }

    TempData["SuccessMessage"] = "Değerlendirme reddedildi ve gizlendi (veritabanında arşivlendi).";
    return RedirectToAction(nameof(Reviews), new { status = returnStatus });
}

private async Task RecalculateMechanicRatingAsync(string mechanicId)
{
    var mechanic = await _userManager.FindByIdAsync(mechanicId);
    if (mechanic == null) return;

    var approvedRatings = await _context.Reviews
        .Where(r => r.MechanicId == mechanicId && r.Status == ReviewStatus.Approved)
        .Select(r => r.Rating)
        .ToListAsync();

    mechanic.TotalReviews = approvedRatings.Count;
    mechanic.AverageRating = approvedRatings.Count > 0
        ? Math.Round(approvedRatings.Average(), 1)
        : 0;

    await _userManager.UpdateAsync(mechanic);
}
}