namespace Domain.Enums;

public enum RequestStatus
{
    Pending = 1,    // Tamirci Bekleniyor (Müşteri istek attı, havuzda bekliyor)
    Accepted = 2,   // Müşteri Ustayı Seçti (Ustanın onayına sunuldu)
    InProgress = 3, // Tamir Aşamasında (Usta işi kabul etti, yola çıkıyor)
    Completed = 4,  // Tamir Edildi (Usta işi bitirdi, puanlama bekleniyor)
    Cancelled = 5   // İptal Edildi / Usta Reddetti
}