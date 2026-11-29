using Application.Interfaces.Repositories;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class RepairRequestRepository : Repository<RepairRequest>, IRepairRequestRepository
{
    public RepairRequestRepository(AppDbContext context) : base(context)
    {
    }

    // Takip koduna göre arıza bulma işleminin EF Core tarafındaki gerçek kodu
    public async Task<RepairRequest?> GetByTrackingCodeAsync(string trackingCode)
    {
        return await _context.RepairRequests
            .Include(r => r.Category) // Çağırırken ürünün kategorisi de gelsin
            .FirstOrDefaultAsync(r => r.TrackingCode == trackingCode);
    }
}