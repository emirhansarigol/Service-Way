using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using RepairSystem.Controllers;
using Xunit;

namespace RepairSystem.UnitTests.Controllers;

public class SuperAdminControllerTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly Mock<UserManager<AppUser>> _mockUserManager;
    private readonly Mock<IMessageProducer> _mockMessageProducer;
    private readonly SuperAdminController _controller;

    public SuperAdminControllerTests()
    {
        // 1. Her test için RAM'de benzersiz isimle SIFIR bir sahte veritabanı kuruyoruz
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);

        // 2. UserManager somut bir sınıf olduğu için Moq'a constructor parametrelerini veriyoruz
        var userStoreMock = new Mock<IUserStore<AppUser>>();
        _mockUserManager = new Mock<UserManager<AppUser>>(
            userStoreMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        // 3. RabbitMQ dublörümüz
        _mockMessageProducer = new Mock<IMessageProducer>();

        // 4. Artık Controller'a null yerine gerçek/dublör bağımlılıklarını veriyoruz
        _controller = new SuperAdminController(
            userManager: _mockUserManager.Object,
            context: _context,
            messageProducer: _mockMessageProducer.Object);

        // 5. TempData kutusunu hazırlıyoruz
        var httpContext = new DefaultHttpContext();
        _controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
    }

    // Her test bittiğinde RAM'de açtığımız sahte veritabanını temizler
    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    // --- DERS 2 TESTLERİ (AYNEN KALIYOR) ---

    [Fact]
    public void SendMailToMechanic_GecerliModelVerildiginde_KuyrugaMesajAtmaliVeIndexeYonlendirmeli()
    {
        // ARRANGE
        var dto = new SendMailDto
        {
            MechanicId = "usta-1",
            ToEmail = "ahmetusta@mail.com",
            Subject = "Yeni Arıza Talebi",
            Body = "Sivas merkezde yeni bir talep oluşturuldu."
        };

        // ACT
        var result = _controller.SendMailToMechanic(dto);

        // ASSERT
        var redirectResult = result.Should().BeOfType<RedirectToActionResult>().Subject;
        redirectResult.ActionName.Should().Be("Index");

        _mockMessageProducer.Verify(
            producer => producer.SendMessage(
                It.Is<EmailNotificationDto>(msg =>
                    msg.ToEmail == dto.ToEmail &&
                    msg.Subject == dto.Subject &&
                    msg.Body == dto.Body),
                "email_queue"),
            Times.Once);

        _controller.TempData["SuccessMessage"].Should().Be($"{dto.ToEmail} adresine e-posta başarıyla sıraya alındı!");
    }

    [Fact]
    public void SendMailToMechanic_ModelGecersizse_KuyrugaMesajAtmamaliVeAyniViewiDonmeli()
    {
        // ARRANGE
        var dto = new SendMailDto
        {
            MechanicId = "usta-1",
            ToEmail = "",
            Subject = "",
            Body = ""
        };
        _controller.ModelState.AddModelError("ToEmail", "E-posta alanı zorunludur.");

        // ACT
        var result = _controller.SendMailToMechanic(dto);

        // ASSERT
        var viewResult = result.Should().BeOfType<ViewResult>().Subject;
        viewResult.Model.Should().Be(dto);

        _mockMessageProducer.Verify(
            producer => producer.SendMessage(It.IsAny<EmailNotificationDto>(), It.IsAny<string>()),
            Times.Never);
    }

    // --- DERS 3 TESTLERİ (YORUM MODERASYONU VE PUAN HESAPLAMA) ---

    [Fact]
    public async Task ApproveReview_YorumBulunamazsa_NotFoundDonmeli()
    {
        // ARRANGE
        // Veritabanı tamamen boş, 999 numaralı bir yorum yok.

        // ACT
        var result = await _controller.ApproveReview(id: 999);

        // ASSERT
        result.Should().BeOfType<NotFoundResult>();

        // Yorum yoksa ustanın puanı da güncellenmeye çalışılmamalı
        _mockUserManager.Verify(
            um => um.UpdateAsync(It.IsAny<AppUser>()),
            Times.Never);
    }

    [Fact]
    public async Task ApproveReview_BekleyenYorumOnaylandiginda_DurumuApprovedOlmaliVeSadeceOnaylilarlaPuanHesaplanmali()
    {
        // ARRANGE
        var mechanic = new AppUser
        {
            Id = "usta-58",
            FirstName = "Ahmet",
            LastName = "Yılmaz",
            TotalReviews = 2,
            AverageRating = 4.5
        };

        // Sahte veritabanına test verilerini ekliyoruz:
        // 2 tane zaten onaylı (5 ve 4 puan), 1 tane reddedilmiş (1 puan - ortalamaya KARIŞMAMALI!),
        // 1 tane de şimdi onaylayacağımız bekleyen yorum (5 puan).
        _context.Reviews.AddRange(
            new Review { Id = 1, MechanicId = mechanic.Id, RepairRequestId = 101, Rating = 5, Comment = "Süper", Status = ReviewStatus.Approved, CreatedAt = DateTime.UtcNow },
            new Review { Id = 2, MechanicId = mechanic.Id, RepairRequestId = 102, Rating = 4, Comment = "İyi", Status = ReviewStatus.Approved, CreatedAt = DateTime.UtcNow },
            new Review { Id = 3, MechanicId = mechanic.Id, RepairRequestId = 103, Rating = 1, Comment = "Spam yorum", Status = ReviewStatus.Rejected, CreatedAt = DateTime.UtcNow },
            new Review { Id = 4, MechanicId = mechanic.Id, RepairRequestId = 104, Rating = 5, Comment = "Çok hızlı geldi", Status = ReviewStatus.Pending, CreatedAt = DateTime.UtcNow }
        );
        await _context.SaveChangesAsync();

        // Dublöre (UserManager) senaryosunu ezberletiyoruz (Setup):
        // "Biri senden 'usta-58' ID'sini isterse, yukarıdaki mechanic nesnesini dön."
        _mockUserManager
            .Setup(um => um.FindByIdAsync(mechanic.Id))
            .ReturnsAsync(mechanic);

        _mockUserManager
            .Setup(um => um.UpdateAsync(It.IsAny<AppUser>()))
            .ReturnsAsync(IdentityResult.Success);

        // ACT
        var result = await _controller.ApproveReview(id: 4, returnStatus: ReviewStatus.Pending);

        // ASSERT
        // 1. Reviews sayfasına doğru filtreyle yönlendirdi mi?
        var redirectResult = result.Should().BeOfType<RedirectToActionResult>().Subject;
        redirectResult.ActionName.Should().Be(nameof(SuperAdminController.Reviews));
        redirectResult.RouteValues!["status"].Should().Be(ReviewStatus.Pending);

        // 2. Veritabanındaki 4 nolu yorumun durumu gerçekten Approved oldu mu?
        var updatedReview = await _context.Reviews.FindAsync(4);
        updatedReview!.Status.Should().Be(ReviewStatus.Approved);

        // 3. Puan doğru hesaplandı mı?
        // Onaylılar: 5, 4, 5 -> Toplam 3 yorum, Ortalama: 14 / 3 = 4.666... -> Yuvarlanmış: 4.7
        // (1 puanlık Rejected yorum dahil edilseydi ortalama 3.8 çıkardı ve test patlardı!)
        mechanic.TotalReviews.Should().Be(3);
        mechanic.AverageRating.Should().Be(4.7);

        // 4. UserManager.UpdateAsync gerçekten bu güncel usta nesnesiyle 1 kez çağrıldı mı?
        _mockUserManager.Verify(um => um.UpdateAsync(mechanic), Times.Once);
    }

    [Fact]
    public async Task RejectReview_BekleyenYorumReddedildiginde_SilinmedenRejectedOlmaliVePuanYenidenHesaplanmamali()
    {
        // ARRANGE
        var pendingReview = new Review
        {
            Id = 10,
            MechanicId = "usta-58",
            RepairRequestId = 201,
            Rating = 2,
            Comment = "Uygunsuz içerik",
            Status = ReviewStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        _context.Reviews.Add(pendingReview);
        await _context.SaveChangesAsync();

        // ACT
        var result = await _controller.RejectReview(id: 10, returnStatus: ReviewStatus.Pending);

        // ASSERT
        var redirectResult = result.Should().BeOfType<RedirectToActionResult>().Subject;
        redirectResult.ActionName.Should().Be(nameof(SuperAdminController.Reviews));

        // Kritik iş kuralı: Yorum veritabanından SİLİNMEMELİ, sadece Rejected olarak arşivlenmeli!
        var reviewInDb = await _context.Reviews.FindAsync(10);
        reviewInDb.Should().NotBeNull();
        reviewInDb!.Status.Should().Be(ReviewStatus.Rejected);

        // Yorum zaten daha önce yayında (Approved) olmadığı için ustanın puanı boşuna hesaplanmamalı
        _mockUserManager.Verify(um => um.FindByIdAsync(It.IsAny<string>()), Times.Never);
        _mockUserManager.Verify(um => um.UpdateAsync(It.IsAny<AppUser>()), Times.Never);
    }

    [Fact]
    public async Task RejectReview_YayindakiTekYorumReddedildiginde_UstaPuaniVeYorumSayisiSifirlanmali()
    {
        // ARRANGE
        var mechanic = new AppUser
        {
            Id = "usta-58",
            FirstName = "Ahmet",
            LastName = "Yılmaz",
            TotalReviews = 1,
            AverageRating = 5.0
        };

        var approvedReview = new Review
        {
            Id = 20,
            MechanicId = mechanic.Id,
            RepairRequestId = 301,
            Rating = 5,
            Comment = "Daha sonra kaldırılacak yorum",
            Status = ReviewStatus.Approved,
            CreatedAt = DateTime.UtcNow
        };
        _context.Reviews.Add(approvedReview);
        await _context.SaveChangesAsync();

        _mockUserManager
            .Setup(um => um.FindByIdAsync(mechanic.Id))
            .ReturnsAsync(mechanic);

        _mockUserManager
            .Setup(um => um.UpdateAsync(It.IsAny<AppUser>()))
            .ReturnsAsync(IdentityResult.Success);

        // ACT
        var result = await _controller.RejectReview(id: 20, returnStatus: ReviewStatus.Approved);

        // ASSERT
        result.Should().BeOfType<RedirectToActionResult>();

        // Yorum silinmeden gizlendi mi?
        var reviewInDb = await _context.Reviews.FindAsync(20);
        reviewInDb.Should().NotBeNull();
        reviewInDb!.Status.Should().Be(ReviewStatus.Rejected);

        // Yayında hiç onaylı yorum kalmadığı için 0'a bölme hatası almadan sıfırlanmalı
        mechanic.TotalReviews.Should().Be(0);
        mechanic.AverageRating.Should().Be(0);

        _mockUserManager.Verify(um => um.UpdateAsync(mechanic), Times.Once);
    }
}