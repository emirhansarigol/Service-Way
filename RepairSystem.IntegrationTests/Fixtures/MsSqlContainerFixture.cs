using DotNet.Testcontainers.Builders;
using Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;
using Xunit;

namespace RepairSystem.IntegrationTests.Fixtures;

public class MsSqlContainerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container;

    // Test sınıflarının veritabanına bağlanmak için okuyacağı dinamik bağlantı cümlesi
    public string ConnectionString { get; private set; } = string.Empty;

    public MsSqlContainerFixture()
    {
        _container = new MsSqlBuilder()
            .WithImage("mcr.microsoft.com/azure-sql-edge:latest")
            .WithPassword("TestSifre123!")
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilMessageIsLogged("SQL Server is now ready for client connections"))
            .Build();
    }

    // Tüm testler başlamadan ÖNCE 1 kez çalışır
    public async Task InitializeAsync()
    {
        // 1. Geçici MSSQL konteynerini Docker'da başlat ve hazır olmasını bekle
        await _container.StartAsync();

        // 2. Bağlantı cümlesindeki varsayılan 'master' veritabanını kendi test veritabanımızla değiştir
        var csBuilder = new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = "RepairSystemTestDb"
        };
        ConnectionString = csBuilder.ConnectionString;

        // 3. Gerçek EF Core Migration'larını (tablolar + 81 il vb.) bu geçici SQL'e uygula
        await using var context = CreateDbContext();
        await context.Database.MigrateAsync();
    }

    // Her testin kendi temiz AppDbContext örneğini alabilmesi için yardımcı metot
    public AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(ConnectionString, sqlOptions =>
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(2),
                    errorNumbersToAdd: null))
            .Options;

        return new AppDbContext(options);
    }

    // Tüm testler bittikten SONRA 1 kez çalışır ve konteyneri yok eder
    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}