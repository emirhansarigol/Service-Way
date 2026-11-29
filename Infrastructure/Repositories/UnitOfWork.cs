using Application.Interfaces;
using Application.Interfaces.Repositories;
using Infrastructure.Data;
using Domain.Entities;

namespace Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    
    // Sistemdeki tüm depolar buraya eklenecek
    public IRepairRequestRepository RepairRequests { get; private set; }
    public IRepository<Review> Reviews { get; private set; }

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
        RepairRequests = new RepairRequestRepository(_context);
        Reviews = new Repository<Review>(_context);
    }

    // Her şey sorunsuz çalışırsa veritabanına yazar, int (etkilenen satır sayısı) döner.
    public async Task<int> CompleteAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}