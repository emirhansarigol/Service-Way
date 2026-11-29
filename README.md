# RepairSystem — Teknik Servis ve Arıza Yönetim Platformu

**RepairSystem**, müşterilerin üyelik gerektirmeden arıza talebi oluşturup şehir ve uzmanlık alanına göre usta seçebildiği; ustaların ve yöneticilerin süreçleri uçtan uca yönetebildiği, **Clean Architecture** ve **mikroservis entegrasyonu** üzerine kurulu modern bir teknik servis platformudur.

Proje, gerçek zamanlı müşteri-usta mesajlaşması için ayrı bir **Python/FastAPI** mikroservisi olan **ArtVoice** ile servisler arası (Service-to-Service) REST ve WebSocket protokolleri üzerinden haberleşir.

---

## Mimari Genel Bakış

```text
[ Tarayıcı (Müşteri & Usta) ]
       │                                      │
       │ HTTP / MVC                           │ WebSocket + REST (JWT)
       ▼                                      ▼
┌───────────────────────────┐        ┌─────────────────────────────────┐
│  RepairSystem (.NET 9)    │  HTTP  │  ArtVoice Service (FastAPI)     │
│  Clean Architecture MVC   │───────▶│  X-Internal-Api-Key Korumalı    │
└──────┬─────────────┬──────┘        └────────┬───────────────┬────────┘
       │             │                        │               │
       ▼             ▼                        ▼               ▼
 [ MS SQL Server ] [ RabbitMQ ]        [ PostgreSQL ]     [ Redis ]
 (Ana İş Verisi)   (E-posta Kuyruğu)   (Sohbet Geçmişi)   (Online Durum)
```

### Temel Mimari Kararlar
- **Clean Architecture:** `Domain`, `Application`, `Infrastructure` ve `RepairSystem` (Presentation) katmanlarıyla gevşek bağlı (loosely coupled) ve test edilebilir yapı.
- **Database-per-Service:** RepairSystem kendi iş verisini **MSSQL**'de, mesajlaşma mikroservisi ArtVoice ise sohbet verisini **PostgreSQL**'de tutar; iki veritabanı yalnızca UUID referanslarıyla eşleşir.
- **Asenkron Bildirim Altyapısı:** Talep onayı, reddi ve tamamlanma e-postaları **RabbitMQ** kuyruğu (`email_queue`) üzerinden arka planda işlenir.
- **Gölge Kullanıcı (Shadow User) & Çift Kilit Güvenliği:** Kayıtsız müşteriler için iş kabul edildiği anda ArtVoice üzerinde otomatik gölge kullanıcı ve özel sohbet kanalı oluşturulur. İş tamamlandığında müşterinin kanal üyeliği ve token erişimi iki taraflı olarak kapatılır; usta ise tüm mesaj geçmişini **salt-okunur arşiv modunda** görüntülemeye devam eder.

---

## Özellikler

### Müşteri Akışı (Üyeliksiz)
- Dinamik şehir ve arıza kategorisi seçimiyle hızlı talep oluşturma.
- Şehir ve uzmanlık alanına göre eşleşen ustaları puan ve yorumlarıyla inceleyip seçme.
- 8 haneli benzersiz **Takip Kodu** ile 4 aşamalı canlı durum takibi (`Talep Alındı` → `Usta Onayladı` → `Tamir Aşamasında` → `İşlem Tamamlandı`).
- Tamir süresince ustayla gerçek zamanlı WebSocket sohbeti.
- İşlem tamamlandığında ustayı puanlama ve değerlendirme.

### Usta (Mechanic) Paneli
- Kendisine atanan iş taleplerini görüntüleme, onaylama (`AcceptJob`), reddetme (`RejectJob`) ve tamamlama (`FinishJob`).
- İşi kabul ettiği anda otomatik açılan canlı sohbet odası üzerinden müşteriyle anlık iletişim.
- Tamamlanan işlerin konuşma kayıtlarına salt-okunur arşiv erişimi.

### Yönetici (SuperAdmin) Paneli
- Sistemdeki ustaları, talepleri ve platform süreçlerini merkezi yönetim.

---

## Teknoloji Yığını

| Alan | Teknoloji |
| :--- | :--- |
| **Backend** | .NET 9, ASP.NET Core MVC, ASP.NET Core Identity |
| **Mimari & Desenler** | Clean Architecture, Repository & Unit of Work, Typed HttpClient |
| **Veritabanı & ORM** | Microsoft SQL Server (Azure SQL Edge), Entity Framework Core (Code-First) |
| **Mesaj Kuyruğu** | RabbitMQ (Producer / Background Consumer) |
| **Canlı Mesajlaşma** | ArtVoice Mikroservisi (FastAPI, WebSockets, PostgreSQL, Redis, JWT) |
| **Yapay Zeka** | Google Gemini API |
| **Konteynerizasyon** | Docker & Docker Compose |

---

## Proje Klasör Yapısı

```text
RepairSystem/
├── Domain/             # Entity sınıfları (RepairRequest, AppUser, Review, City, Category) ve Enum'lar
├── Application/        # Interface sözleşmeleri (IUnitOfWork, IArtVoiceService, IMessageProducer) ve DTO'lar
├── Infrastructure/     # AppDbContext, EF Migrations, Repository'ler, RabbitMQ ve ArtVoice HTTP istemcisi
├── RepairSystem/       # MVC Controllers, Razor Views (Shared/ChatRoom dahil), Program.cs
├── Dockerfile          # Multi-stage .NET 9 build ve runtime imajı
├── docker-compose.yml  # MSSQL, RabbitMQ ve WebApp orkestrasyonu
└── .env.example        # Ortam değişkeni şablonu
```

---

## Kurulum ve Çalıştırma (Docker)

### Gereksinimler
- Docker & Docker Compose
- *(Canlı sohbet özelliği için)* **ArtVoice** servisinin `8000` portunda çalışıyor olması

### Adımlar

1. **Repoyu klonlayın:**
   ```bash
   git clone [https://github.com/KULLANICI_ADIN/RepairSystem.git](https://github.com/KULLANICI_ADIN/RepairSystem.git)
   cd RepairSystem
   ```

2. **Ortam değişkenlerini oluşturun:**
   ```bash
   cp .env.example .env
   ```
   `.env` dosyasını açıp kendi veritabanı şifrenizi, Gemini API anahtarınızı ve ArtVoice ile ortak kullanacağınız `ARTVOICE_INTERNAL_API_KEY` değerini girin.

3. **Servisleri derleyip başlatın:**
   ```bash
   docker compose up --build -d
   ```
   Uygulama ilk açılışta EF Core migration'larını otomatik uygular ve başlangıç verilerini (roller, şehirler, kategoriler, test hesapları) veritabanına işler.

4. **Uygulamaya erişin:**
   - **Web Uygulaması:** `http://localhost:5138`
   - **RabbitMQ Yönetim Paneli:** `http://localhost:15672`

---

## Servisler Arası İletişim (ArtVoice Entegrasyonu)

RepairSystem, sohbet yaşam döngüsünü `X-Internal-Api-Key` başlığıyla korunan 3 dahili uç nokta üzerinden yönetir:

- `POST /api/v1/internal/repair-chat/init` — Usta işi kabul ettiğinde gölge müşteri ve özel sohbet kanalını oluşturur.
- `POST /api/v1/internal/repair-chat/token` — Yetkilendirilmiş usta veya aktif işteki müşteri için kısa ömürlü JWT üretir.
- `POST /api/v1/internal/repair-chat/close` — İş tamamlandığında müşterinin kanal üyeliğini sonlandırır, mesaj geçmişini korur.