using RepairSystem.Middlewares;
using Infrastructure.Data;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Application.Interfaces;
using Infrastructure.Repositories;
using Infrastructure.Services;
using Serilog;

// Bootstrap Logger (Ön Yükleme Loglayıcısı)
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();
try
{
    Log.Information("RepairSystem uygulaması başlatılıyor...");
    var builder = WebApplication.CreateBuilder(args);

    //Asıl Serilog Motorunu Host'a Bağlama
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    // 1. Veritabanı (DbContext) Ayarı - Docker için Retry (Yeniden Deneme) Mekanizması Eklendi
    builder.Services.AddDbContext<AppDbContext>(options => 
        options.UseSqlServer(
            builder.Configuration.GetConnectionString("DefaultConnection"),
            sqlOptions => sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorNumbersToAdd: null)
        ));

    // UnitOfWork ve Servis DI Ayarları
    builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
    builder.Services.AddScoped<IMessageProducer, RabbitMQProducer>();
    builder.Services.AddScoped<IEmailService, SmtpEmailService>();
    builder.Services.AddHostedService<RabbitMQEmailConsumer>();
    builder.Services.AddHttpClient<IArtVoiceService, ArtVoiceService>();

    // 2. Identity (Kimlik ve Rol) Ayarı
    builder.Services.AddIdentity<AppUser, IdentityRole>(options => {
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 6;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/admin";
        options.AccessDeniedPath = "/Home/Error";
    });

    builder.Services.AddControllersWithViews();

    var app = builder.Build();

    // --- 🚀 DOCKER UYUMLU OTOMATİK MIGRATION VE DATA SEEDING ---
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<AppUser>>();

        // 1. Veritabanı yoksa oluştur ve bekleyen Migration'ları (81 İl dahil) otomatik uygula!
        await dbContext.Database.MigrateAsync();

        // 2. Rolleri Oluştur
        string[] roles = { "SuperAdmin", "Mechanic" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 3. Patron (SuperAdmin) Hesabını Oluştur
        var adminEmail = "admin@repair.com";
        if (await userManager.FindByEmailAsync(adminEmail) == null)
        {
            var adminUser = new AppUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FirstName = "Sistem",
                LastName = "Yöneticisi",
                CompanyName = "RepairSystem Merkez",
                EmailConfirmed = true 
            };

            var result = await userManager.CreateAsync(adminUser, "Admin123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "SuperAdmin");
            }
        }

        // 4. Test İçin Ahmet Usta'yı Oluştur
        var mechanicEmail = "ahmetusta@mail.com";
        if (await userManager.FindByEmailAsync(mechanicEmail) == null)
        {
            var mechanic = new AppUser
            {
                UserName = mechanicEmail,
                Email = mechanicEmail,
                FirstName = "Ahmet",
                LastName = "Yılmaz",
                CompanyName = "Yılmaz Teknik Servis",
                ServiceCityId = 58, // Sivas
                ServiceDistrict = "Merkez",
                AverageRating = 4.8,
                TotalReviews = 15,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(mechanic, "Ahmet123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(mechanic, "Mechanic");

                var buzdolabi = await dbContext.Categories.FindAsync(1);
                var camasirMakinesi = await dbContext.Categories.FindAsync(2);
                
                if (buzdolabi != null) mechanic.Specialties.Add(buzdolabi);
                if (camasirMakinesi != null) mechanic.Specialties.Add(camasirMakinesi);
                
                await dbContext.SaveChangesAsync();
            }
        }
    }
    // -------------------------------------------------------------

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    
    // 1. Tüm HTTP isteklerinin özetini ve süresini loglar
    app.UseSerilogRequestLogging(options =>
    {
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
            diagnosticContext.Set("UserAgent", httpContext.Request.Headers.UserAgent.ToString());
            diagnosticContext.Set("UserName", httpContext.User.Identity?.IsAuthenticated == true
                ? httpContext.User.Identity.Name
                : "Anonymous");
        };
    });

    // 2. Hangi URL'nin hangi Controller'a gideceğini çözer
    app.UseRouting();

    // 3. Çerezi (Cookie) okuyup "bu kullanıcı kim?" sorusunu cevaplar
    app.UseAuthentication();

    // 4. "Bu kullanıcının buraya yetkisi var mı?" kontrolünü yapar
    app.UseAuthorization();

    // 5. Kimliği çözülmüş kullanıcıyı LogContext'e yazar (BU YÜZDEN Authentication'dan SONRA olmak zorunda!)
    app.UseMiddleware<LogContextMiddleware>();

    // 6. Bundan sonraki tüm Controller/Servis hatalarını tek yerden yakalar
    app.UseMiddleware<GlobalExceptionMiddleware>();

    app.MapStaticAssets();

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
        .WithStaticAssets();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Uygulama başlatılırken bir hata oluştu!");
}
finally
{
    Log.CloseAndFlush();
}