using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data; // 🚀 EKLENDİ
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace RepairSystem.Controllers;

public class RepairRequestController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<AppUser> _userManager;
    private readonly IMessageProducer _messageProducer;
    private readonly AppDbContext _context; // 🚀 EKLENDİ: Şehirleri ve Kategorileri rahat çekmek için

    // Field'lara ekle:
private readonly IArtVoiceService _artVoiceService;
private readonly IConfiguration _configuration;

// Constructor'ı güncelle:
    public RepairRequestController(
        IUnitOfWork unitOfWork,
        UserManager<AppUser> userManager,
        IMessageProducer messageProducer,
        AppDbContext context,
        IArtVoiceService artVoiceService,
        IConfiguration configuration)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _messageProducer = messageProducer;
        _context = context;
        _artVoiceService = artVoiceService;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        // 🚀 DİNAMİK DROPDOWN: Şehirler ve Kategoriler SQL'den geliyor
        ViewBag.Categories = await _context.Categories.ToListAsync();
        ViewBag.Cities = await _context.Cities.OrderBy(c => c.Name).ToListAsync();
        
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateRepairRequestDto dto)
    {
        if (!ModelState.IsValid) 
        {
            ViewBag.Categories = await _context.Categories.ToListAsync();
            ViewBag.Cities = await _context.Cities.OrderBy(c => c.Name).ToListAsync();
            return View(dto);
        }

        var request = new RepairRequest
        {
            ContactPhone = dto.ContactPhone,
            ContactEmail = dto.ContactEmail,
            IssueDescription = dto.IssueDescription,
            CityId = dto.CityId, // 🚀 GÜNCELLENDİ: Artık metin (string) değil, int ID kaydediyoruz!
            District = dto.District,
            FullAddress = dto.FullAddress,
            CategoryId = dto.CategoryId,
            Status = RequestStatus.Pending
        };

        await _unitOfWork.RepairRequests.AddAsync(request);
        await _unitOfWork.CompleteAsync();

        return RedirectToAction("FindMechanics", new { trackingCode = request.TrackingCode });
    }

   public async Task<IActionResult> FindMechanics(string trackingCode)
    {
        var request = await _unitOfWork.RepairRequests.GetByTrackingCodeAsync(trackingCode);
        if (request == null) return NotFound();

        // 🚀 MÜTHİŞ FİLTRE GÜNCELLENDİ: Metin karşılaştırması yerine "CityId" int eşleşmesi yapıyoruz!
        var mechanics = await _userManager.Users
            .Include(u => u.Specialties)
            .Include(u => u.Reviews)
            .Include(u => u.ServiceCity) // 🚀 EKLENDİ: Şehir adını HTML'de yazdırabilmek için
            .Where(u => u.ServiceCityId == request.CityId && u.Specialties.Any(c => c.Id == request.CategoryId))
            .ToListAsync();

        ViewBag.TrackingCode = trackingCode;
        
        // Şehrin adını DB'den bulup ViewBag'e atalım
        var cityInfo = await _context.Cities.FirstOrDefaultAsync(c => c.Id == request.CityId);
        ViewBag.City = cityInfo?.Name ?? "";
        
        return View(mechanics); 
    }

    [HttpPost]
    public async Task<IActionResult> SelectMechanic(string trackingCode, string mechanicId)
    {
        var request = await _unitOfWork.RepairRequests.GetByTrackingCodeAsync(trackingCode);
        if (request == null) return NotFound();

        request.AssignedMechanicId = mechanicId;
        request.Status = RequestStatus.Accepted; 
        
        _unitOfWork.RepairRequests.Update(request);
        await _unitOfWork.CompleteAsync();

        var mechanic = await _userManager.FindByIdAsync(mechanicId);
        if (mechanic != null && !string.IsNullOrEmpty(mechanic.Email))
        {
            var emailMsg = new EmailNotificationDto
            {
                ToEmail = mechanic.Email,
                Subject = "Yeni Bir İş Talebi Geldi!",
                Body = $"Merhaba {mechanic.FirstName} Usta,\n\nBölgenizden yeni bir arıza talebi aldınız. Müşteri sizi seçti. Lütfen panele girip işi onaylayın veya reddedin."
            };
            _messageProducer.SendMessage(emailMsg, "email_queue");
        }

        return RedirectToAction("Success", new { trackingCode = trackingCode });
    }
    
    public IActionResult Success(string trackingCode)
    {
        ViewBag.TrackingCode = trackingCode;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Review(string trackingCode)
    {
        var request = await _unitOfWork.RepairRequests.GetByTrackingCodeAsync(trackingCode);
        
        if (request == null || request.Status != RequestStatus.Completed) 
            return NotFound();

        if (request.IsReviewed)
        {
            ViewBag.AlreadyReviewed = true;
            return View();
        }

        var mechanic = await _userManager.FindByIdAsync(request.AssignedMechanicId!);
        
        ViewBag.TrackingCode = trackingCode;
        ViewBag.MechanicName = $"{mechanic?.FirstName} {mechanic?.LastName}";
        ViewBag.MechanicId = mechanic?.Id;
        
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Review(string trackingCode, string mechanicId, int rating, string comment)
    {
        var request = await _unitOfWork.RepairRequests.GetByTrackingCodeAsync(trackingCode);
        if (request == null || request.Status != RequestStatus.Completed) 
            return NotFound();

        if (request.IsReviewed)
        {
            ViewBag.AlreadyReviewed = true;
            return View();
        }

       var review = new Review
        {
            MechanicId = mechanicId,
            Rating = rating,
            Comment = comment,
            CreatedAt = DateTime.UtcNow,
            RepairRequestId = request.Id
        };
        await _unitOfWork.Reviews.AddAsync(review);

        var mechanic = await _userManager.FindByIdAsync(mechanicId);
        if (mechanic != null)
        {
            double currentTotalScore = (mechanic.AverageRating * mechanic.TotalReviews) + rating;
            mechanic.TotalReviews += 1;
            mechanic.AverageRating = Math.Round(currentTotalScore / mechanic.TotalReviews, 1);
            
            await _userManager.UpdateAsync(mechanic);
            ViewBag.MechanicName = $"{mechanic.FirstName} {mechanic.LastName}";
        }

        request.IsReviewed = true;
        _unitOfWork.RepairRequests.Update(request);
        
        await _unitOfWork.CompleteAsync();

        ViewBag.Success = true;
        return View(); 
    }

    [HttpGet]
    public IActionResult CheckStatus()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CheckStatus(string trackingCode)
    {
        if (string.IsNullOrEmpty(trackingCode)) return View();

        var request = await _unitOfWork.RepairRequests.GetByTrackingCodeAsync(trackingCode);
        
        if (request == null)
        {
            ViewBag.Error = "Bu koda ait bir talep bulunamadı. Lütfen kodu kontrol edin.";
            return View();
        }
        
        return View(request);
    }
    [HttpGet]
    public async Task<IActionResult> Chat(string trackingCode)
    {
        if (string.IsNullOrWhiteSpace(trackingCode))
            return RedirectToAction("CheckStatus");

        var request = await _unitOfWork.RepairRequests.GetByTrackingCodeAsync(trackingCode);
        if (request == null) return NotFound();

        // KRİTİK KURAL: Müşteri SADECE iş "InProgress" (devam ediyor) durumundayken sohbete girebilir.
        // İş bittiyse (Completed) veya henüz onaylanmadıysa erişim tamamen engellenir!
        if (request.Status != RequestStatus.InProgress ||
            string.IsNullOrEmpty(request.ArtVoiceChannelId) ||
            string.IsNullOrEmpty(request.ArtVoiceGuestUserId))
        {
            TempData["ErrorMessage"] = "Bu talep için canlı mesajlaşma şu an aktif değil.";
            return RedirectToAction("CheckStatus");
        }

        var token = await _artVoiceService.GetTokenAsync(request.ArtVoiceGuestUserId);
        if (string.IsNullOrEmpty(token))
        {
            TempData["ErrorMessage"] = "Mesajlaşma servisine şu an ulaşılamıyor.";
            return RedirectToAction("CheckStatus");
        }

        ViewBag.ArtVoicePublicUrl = (_configuration["ArtVoice:PublicUrl"] ?? "http://localhost:8000").TrimEnd('/');
        ViewBag.ChannelId = request.ArtVoiceChannelId;
        ViewBag.Token = token;
        ViewBag.CurrentUserId = request.ArtVoiceGuestUserId;
        ViewBag.TrackingCode = request.TrackingCode;
        ViewBag.IsReadOnly = false;
        ViewBag.ChatTitle = $"Talep #{request.TrackingCode} — Usta ile Canlı Sohbet";
        ViewBag.BackUrl = Url.Action("CheckStatus", "RepairRequest");

        return View("ChatRoom");
    }
    
}