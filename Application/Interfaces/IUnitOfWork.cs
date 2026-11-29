using Application.Interfaces.Repositories;
using Domain.Entities;

namespace Application.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IRepairRequestRepository RepairRequests { get; }
    
    // Değişiklikleri veritabanına toplu olarak kaydetmek için

    IRepository<Review> Reviews { get; } 
    
    Task<int> CompleteAsync();
    
}