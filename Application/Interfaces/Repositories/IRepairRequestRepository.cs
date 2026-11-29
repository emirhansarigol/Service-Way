using Domain.Entities;

namespace Application.Interfaces.Repositories;

public interface IRepairRequestRepository : IRepository<RepairRequest>
{
    // Özel metot: Ziyaretçi müşterinin takip koduyla arızasını bulmak için
    Task<RepairRequest?> GetByTrackingCodeAsync(string trackingCode);
    
    // Konuma göre en yakın talepleri getiren özel bir metot da buraya eklenebilir
}