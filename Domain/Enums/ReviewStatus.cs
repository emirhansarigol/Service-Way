namespace Domain.Enums;

public enum ReviewStatus
{
    Pending = 0,   // SuperAdmin onayı bekliyor
    Approved = 1,  // Onaylandı, yayında ve ortalamaya dahil
    Rejected = 2   // Reddedildi, yayınlanmayacak
}