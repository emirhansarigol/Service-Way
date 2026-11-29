using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace RepairSystem.Controllers;

[Authorize(Roles = "Mechanic")]
public class MechanicController : Controller
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<AppUser> _userManager;
    private readonly IMessageProducer _messageProducer;
    private readonly IArtVoiceService _artVoiceService;
    private readonly IConfiguration _configuration;

    public MechanicController(
        IUnitOfWork unitOfWork,
        UserManager<AppUser> userManager,
        IMessageProducer messageProducer,
        IArtVoiceService artVoiceService,
        IConfiguration configuration)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _messageProducer = messageProducer;
        _artVoiceService = artVoiceService;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var mechanicId = _userManager.GetUserId(User);

        var myJobs = await _unitOfWork.RepairRequests
            .FindAsync(r => r.AssignedMechanicId == mechanicId);

        return View(myJobs);
    }

    [HttpPost]
    public async Task<IActionResult> AcceptJob(int requestId)
    {
        var mechanic = await _userManager.GetUserAsync(User);
        if (mechanic == null) return Unauthorized();

        var request = await _unitOfWork.RepairRequests.GetByIdAsync(requestId);
        if (request == null || request.AssignedMechanicId != mechanic.Id) return NotFound();

        // 1. Durumu "İşlemde" yap
        request.Status = RequestStatus.InProgress;

        // 2. ArtVoice üzerinde usta ve müşteri için sohbet odasını başlat
        if (string.IsNullOrEmpty(request.ArtVoiceChannelId))
        {
            try
            {
                var chatInit = await _artVoiceService.InitChatAsync(
                    request.TrackingCode,
                    mechanic.Email ?? $"{mechanic.Id}@repairsystem.local",
                    mechanic.FirstName ?? "Usta",
                    mechanic.LastName ?? ""
                );

                if (chatInit != null)
                {
                    request.ArtVoiceChannelId = chatInit.ChannelId;
                    request.ArtVoiceMechanicUserId = chatInit.MechanicArtVoiceId;
                    request.ArtVoiceGuestUserId = chatInit.GuestArtVoiceId;
                }
            }
            catch (Exception ex)
            {
                // ArtVoice geçici olarak kapalıysa iş kabul süreci çökmesin
                Console.WriteLine($"[ArtVoice Init Hatası]: {ex.Message}");
            }
        }

        _unitOfWork.RepairRequests.Update(request);
        await _unitOfWork.CompleteAsync();

        // 3. Müşteriye bildirim maili kuyruğa at
        if (!string.IsNullOrEmpty(request.ContactEmail))
        {
            var emailMsg = new EmailNotificationDto
            {
                ToEmail = request.ContactEmail,
                Subject = "Müjde! Ustanız İşinizi Kabul Etti",
                Body = $"Merhaba,\n\n{request.TrackingCode} takip kodlu tamirat talebiniz seçtiğiniz usta tarafından kabul edilmiştir. Takip kodunuzla sitemize girerek ustanızla canlı mesajlaşabilirsiniz.\n\nBizi tercih ettiğiniz için teşekkür ederiz."
            };
            _messageProducer.SendMessage(emailMsg, "email_queue");
        }

        return RedirectToAction("Dashboard");
    }

    [HttpPost]
    public async Task<IActionResult> FinishJob(int requestId)
    {
        var mechanicId = _userManager.GetUserId(User);
        var request = await _unitOfWork.RepairRequests.GetByIdAsync(requestId);
        if (request == null || request.AssignedMechanicId != mechanicId) return NotFound();

        // 1. Durumu "Tamamlandı" yap
        request.Status = RequestStatus.Completed;
        _unitOfWork.RepairRequests.Update(request);
        await _unitOfWork.CompleteAsync();

        // 2. Müşteriyi ArtVoice kanalından çıkar (Geçmiş mesajlar usta için korunur)
        if (!string.IsNullOrEmpty(request.ArtVoiceChannelId) && !string.IsNullOrEmpty(request.ArtVoiceGuestUserId))
        {
            try
            {
                await _artVoiceService.CloseChatAsync(request.ArtVoiceChannelId, request.ArtVoiceGuestUserId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ArtVoice Close Hatası]: {ex.Message}");
            }
        }

        // 3. Müşteriye değerlendirme maili at
        if (!string.IsNullOrEmpty(request.ContactEmail))
        {
            var emailMsg = new EmailNotificationDto
            {
                ToEmail = request.ContactEmail,
                Subject = "Tamirat Tamamlandı! Ustanızı Değerlendirin",
                Body = $"Tamirat işleminiz başarıyla bitirilmiştir. Lütfen {request.TrackingCode} takip kodunuzla sitemize girip ustanızı puanlayın."
            };
            _messageProducer.SendMessage(emailMsg, "email_queue");
        }

        return RedirectToAction("Dashboard");
    }

    [HttpPost]
    public async Task<IActionResult> RejectJob(int requestId)
    {
        var mechanicId = _userManager.GetUserId(User);
        var request = await _unitOfWork.RepairRequests.GetByIdAsync(requestId);
        if (request == null || request.AssignedMechanicId != mechanicId) return NotFound();

        request.AssignedMechanicId = null;
        request.Status = RequestStatus.Pending;
        _unitOfWork.RepairRequests.Update(request);
        await _unitOfWork.CompleteAsync();

        if (!string.IsNullOrEmpty(request.ContactEmail))
        {
            var emailMsg = new EmailNotificationDto
            {
                ToEmail = request.ContactEmail,
                Subject = "Talebiniz Hakkında Bilgilendirme",
                Body = "Seçtiğiniz usta şu an müsait olmadığı için talebi geri çevirdi. Lütfen sitemize girerek farklı bir usta seçiniz."
            };
            _messageProducer.SendMessage(emailMsg, "email_queue");
        }

        return RedirectToAction("Dashboard");
    }

    // USTA SOHBET VE GEÇMİŞ MESAJ EKRANI
    [HttpGet]
    public async Task<IActionResult> Chat(int requestId)
    {
        var mechanicId = _userManager.GetUserId(User);
        var request = await _unitOfWork.RepairRequests.GetByIdAsync(requestId);

        if (request == null || request.AssignedMechanicId != mechanicId)
            return NotFound();

        if (string.IsNullOrEmpty(request.ArtVoiceChannelId) || string.IsNullOrEmpty(request.ArtVoiceMechanicUserId))
        {
            TempData["ErrorMessage"] = "Bu talep için henüz bir sohbet odası başlatılmamış.";
            return RedirectToAction("Dashboard");
        }

        var token = await _artVoiceService.GetTokenAsync(request.ArtVoiceMechanicUserId);
        if (string.IsNullOrEmpty(token))
        {
            TempData["ErrorMessage"] = "Mesajlaşma servisine şu an ulaşılamıyor.";
            return RedirectToAction("Dashboard");
        }

        // Tarayıcı (JS) doğrudan localhost:8000'e bağlanır
        ViewBag.ArtVoicePublicUrl = (_configuration["ArtVoice:PublicUrl"] ?? "http://localhost:8000").TrimEnd('/');
        ViewBag.ChannelId = request.ArtVoiceChannelId;
        ViewBag.Token = token;
        ViewBag.CurrentUserId = request.ArtVoiceMechanicUserId;
        ViewBag.TrackingCode = request.TrackingCode;
        ViewBag.IsReadOnly = request.Status == RequestStatus.Completed; // İş bittiyse sadece geçmiş okunur

        ViewBag.ChatTitle = $"Talep #{request.TrackingCode} — Müşteri Sohbeti";
        ViewBag.BackUrl = Url.Action("Dashboard", "Mechanic");
        return View("ChatRoom");
    }
}