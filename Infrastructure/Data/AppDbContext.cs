using Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories { get; set; }
    public DbSet<RepairRequest> RepairRequests { get; set; }
    
    // YENİ EKLENEN PUANLAMA TABLOMUZ
    public DbSet<Review> Reviews { get; set; }
    public DbSet<City> Cities { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // 1. Ziyaretçi/Kayıtlı Müşteri İlişkisi
        builder.Entity<RepairRequest>()
            .HasOne(r => r.User)
            .WithMany(u => u.RepairRequests)
            .HasForeignKey(r => r.UserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict); // Silme çakışmasını önler

        // 2. Seçilen Tamirci İlişkisi (YENİ)
        builder.Entity<RepairRequest>()
            .HasOne(r => r.AssignedMechanic)
            .WithMany() // Tamircinin üzerinden taleplere gitmeye gerek yok, tek yönlü yeterli
            .HasForeignKey(r => r.AssignedMechanicId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // 3. Değerlendirme (Review) İlişkisi (YENİ)
        builder.Entity<Review>()
            .HasOne(r => r.Mechanic)
            .WithMany(u => u.Reviews)
            .HasForeignKey(r => r.MechanicId)
            .IsRequired(true)
            .OnDelete(DeleteBehavior.Restrict);

        // 4. Kategori ve Talep İlişkisi
        builder.Entity<RepairRequest>()
            .HasOne(r => r.Category)
            .WithMany(c => c.RepairRequests)
            .HasForeignKey(r => r.CategoryId)
            .IsRequired(true);

        // 5. Takip Kodu Benzersizliği
        builder.Entity<RepairRequest>()
            .HasIndex(r => r.TrackingCode)
            .IsUnique();

        // Varsayılan Kategorilerimiz (Data Seeding)
        builder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Buzdolabı", Description = "Buzdolabı" },
            new Category { Id = 2, Name = "Çamaşır Makinesi", Description = "Çamaşır Makinesi" },
            new Category { Id = 3, Name = "Kombi", Description = "Kombi" }
        );
        builder.Entity<AppUser>()
            .HasMany(u => u.Specialties)
            .WithMany(c => c.Mechanics)
            .UsingEntity(j => j.ToTable("MechanicSpecialties"));
        builder.Entity<City>().HasData(
    new City { Id = 1, Name = "Adana" },
    new City { Id = 2, Name = "Adıyaman" },
    new City { Id = 3, Name = "Afyonkarahisar" },
    new City { Id = 4, Name = "Ağrı" },
    new City { Id = 5, Name = "Amasya" },
    new City { Id = 6, Name = "Ankara" },
    new City { Id = 7, Name = "Antalya" },
    new City { Id = 8, Name = "Artvin" },
    new City { Id = 9, Name = "Aydın" },
    new City { Id = 10, Name = "Balıkesir" },
    new City { Id = 11, Name = "Bilecik" },
    new City { Id = 12, Name = "Bingöl" },
    new City { Id = 13, Name = "Bitlis" },
    new City { Id = 14, Name = "Bolu" },
    new City { Id = 15, Name = "Burdur" },
    new City { Id = 16, Name = "Bursa" },
    new City { Id = 17, Name = "Çanakkale" },
    new City { Id = 18, Name = "Çankırı" },
    new City { Id = 19, Name = "Çorum" },
    new City { Id = 20, Name = "Denizli" },
    new City { Id = 21, Name = "Diyarbakır" },
    new City { Id = 22, Name = "Edirne" },
    new City { Id = 23, Name = "Elazığ" },
    new City { Id = 24, Name = "Erzincan" },
    new City { Id = 25, Name = "Erzurum" },
    new City { Id = 26, Name = "Eskişehir" },
    new City { Id = 27, Name = "Gaziantep" },
    new City { Id = 28, Name = "Giresun" },
    new City { Id = 29, Name = "Gümüşhane" },
    new City { Id = 30, Name = "Hakkâri" },
    new City { Id = 31, Name = "Hatay" },
    new City { Id = 32, Name = "Isparta" },
    new City { Id = 33, Name = "Mersin" },
    new City { Id = 34, Name = "İstanbul" },
    new City { Id = 35, Name = "İzmir" },
    new City { Id = 36, Name = "Kars" },
    new City { Id = 37, Name = "Kastamonu" },
    new City { Id = 38, Name = "Kayseri" },
    new City { Id = 39, Name = "Kırklareli" },
    new City { Id = 40, Name = "Kırşehir" },
    new City { Id = 41, Name = "Kocaeli" },
    new City { Id = 42, Name = "Konya" },
    new City { Id = 43, Name = "Kütahya" },
    new City { Id = 44, Name = "Malatya" },
    new City { Id = 45, Name = "Manisa" },
    new City { Id = 46, Name = "Kahramanmaraş" },
    new City { Id = 47, Name = "Mardin" },
    new City { Id = 48, Name = "Muğla" },
    new City { Id = 49, Name = "Muş" },
    new City { Id = 50, Name = "Nevşehir" },
    new City { Id = 51, Name = "Niğde" },
    new City { Id = 52, Name = "Ordu" },
    new City { Id = 53, Name = "Rize" },
    new City { Id = 54, Name = "Sakarya" },
    new City { Id = 55, Name = "Samsun" },
    new City { Id = 56, Name = "Siirt" },
    new City { Id = 57, Name = "Sinop" },
    new City { Id = 58, Name = "Sivas" },
    new City { Id = 59, Name = "Tekirdağ" },
    new City { Id = 60, Name = "Tokat" },
    new City { Id = 61, Name = "Trabzon" },
    new City { Id = 62, Name = "Tunceli" },
    new City { Id = 63, Name = "Şanlıurfa" },
    new City { Id = 64, Name = "Uşak" },
    new City { Id = 65, Name = "Van" },
    new City { Id = 66, Name = "Yozgat" },
    new City { Id = 67, Name = "Zonguldak" },
    new City { Id = 68, Name = "Aksaray" },
    new City { Id = 69, Name = "Bayburt" },
    new City { Id = 70, Name = "Karaman" },
    new City { Id = 71, Name = "Kırıkkale" },
    new City { Id = 72, Name = "Batman" },
    new City { Id = 73, Name = "Şırnak" },
    new City { Id = 74, Name = "Bartın" },
    new City { Id = 75, Name = "Ardahan" },
    new City { Id = 76, Name = "Iğdır" },
    new City { Id = 77, Name = "Yalova" },
    new City { Id = 78, Name = "Karabük" },
    new City { Id = 79, Name = "Kilis" },
    new City { Id = 80, Name = "Osmaniye" },
    new City { Id = 81, Name = "Düzce" }
);
    }
}