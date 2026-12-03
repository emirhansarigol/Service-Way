using Application.Interfaces;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using RepairSystem.Controllers;
using RepairSystem.IntegrationTests.Fixtures;
using Xunit;

namespace RepairSystem.IntegrationTests.Controllers;

public class SuperAdminCategoryIntegrationTests : IClassFixture<MsSqlContainerFixture>, IDisposable
{
    private readonly AppDbContext _context;
    private readonly SuperAdminController _controller;

    // xUnit, tek seferde ayağa kaldırdığı MsSqlContainerFixture nesnesini buraya otomatik enjekte eder
    public SuperAdminCategoryIntegrationTests(MsSqlContainerFixture fixture)
    {
        // Her test metodu için ortak Docker SQL'e bağlanan taze bir AppDbContext açıyoruz
        _context = fixture.CreateDbContext();

        _controller = new SuperAdminController(
            userManager: null!,
            context: _context,
            messageProducer: Mock.Of<IMessageProducer>());

        var httpContext = new DefaultHttpContext();
        _controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    [Fact]
    public async Task GercekSqlServer_MigrationlarUygulanmisVe81IlYuklenmisOlmali()
    {
        // ACT
        var canConnect = await _context.Database.CanConnectAsync();
        var cityCount = await _context.Cities.CountAsync();

        // ASSERT
        canConnect.Should().BeTrue();
        cityCount.Should().Be(81);
    }

    [Fact]
    public async Task AddCategory_GecerliVeriVerildiginde_GercekSqlServeraKaydetmeli()
    {
        // ARRANGE
        var uniqueCategoryName = $"Klima Tamiri {Guid.NewGuid():N}";
        var description = "Split ve inverter klima bakımı";

        // ACT
        var result = await _controller.AddCategory(uniqueCategoryName, description);

        // ASSERT
        // 1. Doğru sayfaya yönlendirdi mi?
        var redirectResult = result.Should().BeOfType<RedirectToActionResult>().Subject;
        redirectResult.ActionName.Should().Be("Categories");

        // 2. ÇOK ÖNEMLİ: EF Core'un RAM önbelleğini (ChangeTracker) temizliyoruz ki
        // veriyi bellekten değil, GERÇEK SQL SERVER DİSKİNDEN okuyarak doğrulayalım!
        _context.ChangeTracker.Clear();

        var savedCategory = await _context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Name == uniqueCategoryName);

        savedCategory.Should().NotBeNull();
        savedCategory!.Id.Should().BeGreaterThan(0); // SQL Server Identity otomatik ID üretti mi?
        savedCategory.Description.Should().Be(description);
    }

    [Fact]
    public async Task DeleteCategory_BagliUstaVarken_SilmemeliVeHataMesajiVermeli()
    {
        // ARRANGE
        // 1. Gerçek SQL'e test için bir kategori ve bir usta ekleyip çoka-çok (Many-to-Many) bağlayalım
        var category = new Category
        {
            Name = $"Kombi Servisi {Guid.NewGuid():N}",
            Description = "Kombi bakım ve onarım"
        };

        var mechanic = new AppUser
        {
            UserName = $"testusta_{Guid.NewGuid():N}@mail.com",
            Email = $"testusta_{Guid.NewGuid():N}@mail.com",
            FirstName = "Mehmet",
            LastName = "Demir",
            CompanyName = "Demir Isı Teknik",
            EmailConfirmed = true
        };

        // Çoka-çok ilişkiyi kuruyoruz (SQL'de ara tabloya satır yazacak)
        mechanic.Specialties.Add(category);

        _context.Users.Add(mechanic);
        await _context.SaveChangesAsync();

        // Önbelleği temizle ki DeleteCategory metodu veriyi sıfırdan SQL JOIN (.Include) ile çekmek zorunda kalsın
        _context.ChangeTracker.Clear();

        // ACT
        var result = await _controller.DeleteCategory(category.Id);

        // ASSERT
        var redirectResult = result.Should().BeOfType<RedirectToActionResult>().Subject;
        redirectResult.ActionName.Should().Be("Categories");

        // 1. Controller silmeyi engelleyip hata mesajı koydu mu?
        _controller.TempData["ErrorMessage"].Should().NotBeNull();
        _controller.TempData["ErrorMessage"]!.ToString().Should().Contain("silinemez");

        // 2. Kategori gerçekten SQL Server'da hâlâ duruyor mu?
        _context.ChangeTracker.Clear();
        var categoryInDb = await _context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == category.Id);

        categoryInDb.Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteCategory_BagliKayitYokken_GercekSqlServerdanSilmeli()
    {
        // ARRANGE
        var category = new Category
        {
            Name = $"Silinecek Kategori {Guid.NewGuid():N}",
            Description = "Hiçbir usta veya talebe bağlı değil"
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        // Önbelleği temizle
        _context.ChangeTracker.Clear();

        // ACT
        var result = await _controller.DeleteCategory(category.Id);

        // ASSERT
        var redirectResult = result.Should().BeOfType<RedirectToActionResult>().Subject;
        redirectResult.ActionName.Should().Be("Categories");
        _controller.TempData["SuccessMessage"].Should().Be("Kategori başarıyla silindi!");

        // Gerçek SQL Server'dan gerçekten silinmiş mi kontrol et
        _context.ChangeTracker.Clear();
        var deletedCategory = await _context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == category.Id);

        deletedCategory.Should().BeNull();
    }
}