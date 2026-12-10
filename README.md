# 🐾 Vet-Clinic — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B231210071
- **Adı Soyadı:** Oğuzhan Öztürk
- **Ders Grubu:** 1B
- **GitHub Bağlantısı:** https://github.com/oguzhanOzturk000/Vet-Clinic

---

## 📋 Proje Hakkında

**Vet-Clinic**, ASP.NET Core MVC (.NET 10 LTS) ve PostgreSQL kullanılarak geliştirilmiş bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir. Tek klinik modeli üzerinde kurgulanan sistem; kliniğin çalışma saatleri doğrultusunda sunduğu hizmetleri (muayene, aşı, parazit uygulaması, diş temizliği vb.), veteriner hekimlerin uzmanlık alanları ile mesai saatlerini, evcil hayvan profillerini, aşı takvimlerini, muayene notlarını ve randevu onay süreçlerini tek platformda yönetir.

Uygulama ayrıca harici yapay zekâ istemcilerinin (MCP Inspector, VS Code, Claude Desktop vb.) bağlanabileceği yetkilendirme korumalı bir **MCP (Model Context Protocol) Sunucusu** (`/mcp`) ve web arayüzünün sağ alt köşesinden erişilebilen yerleşik bir **Klinik AI Asistanı** içerir.

### Temel Özellikler ve İş Kuralları
- **Tam CRUD İşlemleri:** Hizmet, Veteriner, Evcil Hayvan, Aşı Kaydı ve Randevu varlıkları için hem istemci (jQuery Unobtrusive Validation) hem sunucu (`DataAnnotations`, `ModelState.IsValid`, `ValidateAntiForgeryToken`) tarafında doğrulamalı tam CRUD işlemleri.
- **Rol Bazlı Yetkilendirme ve IDOR Koruması:**
  - **Admin:** Hizmetleri, veteriner hekimleri, tüm kayıtları, onay bekleyen randevuları ve hizmet bazlı ciro raporlarını **Admin Paneli** (`/Admin`) üzerinden yönetir.
  - **Veteriner:** Yalnızca kendisine atanan randevuları görüntüler, onaylar veya reddeder ve tamamlanan randevulara **muayene notu** girer.
  - **Üye (Hayvan Sahibi):** Birden fazla evcil hayvan kaydedebilir; yalnızca kendi evcil hayvanlarını, aşı kayıtlarını ve randevularını görüntüler/yönetir. URL üzerinden `id` değiştirilerek başka bir kullanıcının verisine erişim (IDOR) engellenmiştir.
- **Akıllı Randevu ve Çakışma Denetimi:** Randevular `Bekliyor` durumunda oluşturulur. Sistem; hekimin tanımlı mesai saatlerini ve seçilen hizmetin süresini (`SureDakika`) dikkate alarak mesai dışı veya mevcut randevularla çakışan talepleri engeller ve kullanıcıyı uyarır. Randevu oluşturulduğu andaki hizmet süresi ve ücreti kayıt altına alınır.
- **Ortak Servis Katmanı:** MVC controller'ları, REST API uçları, MCP araçları ve site içi AI Asistanı aynı servis katmanı (`IRandevuServisi`, `IKlinikRaporServisi`) üzerinden çalışır; iş kuralları tek merkezde tutulur.

---

## 🛠️ Kullanılan Teknolojiler

| Katman | Teknoloji |
| :--- | :--- |
| **Backend & Çatı** | ASP.NET Core MVC (.NET 10 LTS), C# |
| **Veritabanı & ORM** | PostgreSQL, Entity Framework Core (Code First, Migration), LINQ |
| **Kimlik & Güvenlik** | ASP.NET Core Identity, Cookie Authentication, Data Protection Bearer Token |
| **Yapay Zekâ & MCP** | `ModelContextProtocol.AspNetCore` (Streamable HTTP), Yerleşik AI Asistanı / Opsiyonel Gemini API |
| **Frontend** | Razor Views, Tag Helpers, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery |

---

## 🗄️ Veritabanı Modeli (ER Diyagramı)

Veritabanı Code First yaklaşımı ve EF Core Migration kullanılarak PostgreSQL üzerinde oluşturulmuştur.

```mermaid
erDiagram
    UYGULAMA_KULLANICISI ||--o{ EVCIL_HAYVAN : "sahip olur"
    UYGULAMA_KULLANICISI ||--o| VETERINER : "hekim hesabi"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "asi gecmisi"
    EVCIL_HAYVAN ||--o{ RANDEVU : "muayene olur"
    VETERINER ||--o{ RANDEVU : "bakar"
    HIZMET ||--o{ RANDEVU : "uygulanir"
    VETERINER ||--o{ VETERINER_HIZMET : "verebilir"
    HIZMET ||--o{ VETERINER_HIZMET : "kapsar"

    UYGULAMA_KULLANICISI {
        string Id PK
        string AdSoyad
        string Email
    }
    HIZMET {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    VETERINER {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        time MesaiBaslangic
        time MesaiBitis
        string KullaniciId FK
    }
    VETERINER_HIZMET {
        int VeterinerId PK,FK
        int HizmetId PK,FK
    }
    EVCIL_HAYVAN {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
        string SahipId FK
    }
    ASI_KAYDI {
        int Id PK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
        int EvcilHayvanId FK
    }
    RANDEVU {
        int Id PK
        datetime RandevuTarihi
        int SureDakika
        decimal Ucret
        enum Durum
        string MuayeneNotu
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
    }
```

### Tablo İlişkileri Özeti
- **UygulamaKullanicisi – EvcilHayvan (`1:N`):** Bir hayvan sahibi birden fazla evcil hayvan kaydedebilir.
- **UygulamaKullanicisi – Veteriner (`1:1`):** Hekim rolündeki kullanıcılar kendi veteriner profilleriyle eşleşerek yalnızca kendi randevularını yönetir.
- **Veteriner – Hizmet (`N:M`):** Bir veteriner hekim birden fazla hizmet verebilir, bir hizmet birden fazla hekim tarafından sunulabilir (`VeterinerHizmet` ara tablosu).
- **EvcilHayvan – AsiKaydi (`1:N`):** Her evcil hayvanın geçmiş ve planlanmış sonraki doz aşı kayıtları takip edilir.
- **Randevu:** `EvcilHayvan`, `Veteriner` ve `Hizmet` tablolarını birleştirir; randevu anındaki `SureDakika`, `Ucret`, onay `Durum`u (`Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`) ve `MuayeneNotu` alanlarını saklar.

---

## 🚀 Kurulum ve Çalıştırma

### 1. Gereksinimler
- .NET 10 SDK
- PostgreSQL 15+
- *(MCP Inspector ile harici test için opsiyonel)* Node.js LTS

### 2. Gizli Yapılandırma (User Secrets)
Veritabanı bağlantı dizesi parolaları ve API anahtarları güvenlik gereği depoya eklenmez; yerel ortamda **User Secrets** ile tanımlanır:

```bash
git clone https://github.com/oguzhanOzturk000/Vet-Clinic.git
cd Vet-Clinic
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=VetClinicDb;Username=postgres;Password=SIFRENIZ"
```

*(Opsiyonel — AI Asistanı harici Gemini API modunda çalıştırmak isterseniz:)*
```bash
dotnet user-secrets set "Gemini:ApiKey" "GEMINI_API_ANAHTARINIZ"
```

### 3. Veritabanı Migration ve Başlatma
```bash
dotnet ef database update
dotnet run
```

İlk çalıştırmada `SeedData` sınıfı rolleri (`Admin`, `Veteriner`, `Uye`), örnek hizmetleri, veteriner hekimleri ve başlangıç hesaplarını otomatik oluşturur:
- **Admin Hesabı:** `b231210071@sakarya.edu.tr` / Şifre: `sau`
- **Veteriner & Üye Testi:** `SeedData` ile eklenen hekim hesaplarıyla giriş yapılabilir; ayrıca **Kayıt Ol** sayfasından yeni `Üye` (hayvan sahibi) hesabı oluşturulabilir.

---

## 🔌 REST API Uçları

Tüm API uçları veritabanı entity'leri yerine **DTO** döndürür, LINQ filtrelemeleri kullanır ve standart HTTP durum kodlarını (`200 OK`, `201 Created`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`) üretir.

| Metot | Uç Nokta | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinerler` | Herkese Açık | Veterinerleri listeler (`uzmanlik` ve `hizmetId` LINQ filtreli) |
| `GET` | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15` | Herkese Açık | Belirtilen hizmet ve tarih için uygun hekimleri ve boş saat dilimlerini getirir |
| `GET` | `/api/evcil-hayvanlar/{id}/asi-takvimi` | Giriş Yapmış (IDOR Korumalı) | Evcil hayvanın geçmiş ve yaklaşan aşı takvimini döner |
| `GET` | `/api/raporlar/hizmet-ciro` | `Admin` | Hizmet türüne göre randevu sayısı ve toplam ciro raporunu döner |
| `POST` | `/api/randevular` | Giriş Yapmış | Mesai ve çakışma kontrolleriyle `Bekliyor` durumunda randevu oluşturur |
| `POST` | `/api/hesap/token` | Herkese Açık | MCP istemcileri için süreli `Bearer` token üretir |
| `POST` | `/api/asistan/sohbet` | Herkese Açık (Kişisel veride giriş zorunlu) | Site içi AI Asistan sohbet ucu |

### Örnek API İsteği ve Cevabı

**İstek:**
```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15 HTTP/1.1
Host: localhost:5063
Accept: application/json
```

**Cevap (`200 OK`):**
```json
[
  {
    "veterinerId": 1,
    "adSoyad": "Dr. Ahmet Yılmaz",
    "uzmanlikAlani": "Küçük Hayvan",
    "uygunSaatler": ["09:00", "09:30", "10:00", "10:30", "11:00"]
  }
]
```

---

## 🤖 Yapay Zekâ Entegrasyonu (MCP Sunucusu & AI Asistan)

Uygulama, `ModelContextProtocol.AspNetCore` paketi ile `/mcp` uç noktasında **Streamable HTTP** tabanlı bir MCP sunucusu sunar.

- **Yetkilendirme:** `/mcp` ucu `McpYetki` politikasıyla (Cookie veya `POST /api/hesap/token` ile üretilen Data Protection tabanlı `Bearer` token) korunur; yetkisiz istekler `401 Unauthorized` döner.
- **Veri İzolasyonu ve Ortak Servisler:** Araçlar `IHttpContextAccessor` üzerinden oturum açmış kullanıcıyı doğrular ve MVC/API ile aynı servis katmanını kullanarak yalnızca ilgili kullanıcının yetkili olduğu verileri döndürür.

### Sunulan MCP Araçları

| Araç Adı | Tür | Parametreler | Açıklama |
| :--- | :--- | :--- | :--- |
| `hizmetleri_listele` | Okuma | — | Klinikte sunulan hizmetleri (ID, süre, ücret) listeler |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` (`YYYY-AA-GG`) | Seçilen hizmet ve tarih için müsait hekimleri ve boş saatleri döner |
| `asi_takvimi` | Okuma | `hayvanAdi` | Kullanıcının yetkili olduğu evcil hayvanın geçmiş ve yaklaşan aşılarını getirir |
| `randevularim` | Okuma | — | Kullanıcının rolüne göre randevularını listeler |
| `randevu_olustur` | **Veri Yazma** | `hayvanAdi`, `veterinerId`, `hizmetId`, `tarihSaat` | İş kurallarından geçirerek `Bekliyor` durumunda randevu oluşturur; çakışma varsa nedenini açıklar |

### Örnek MCP Araç Çağrısı (`asi_takvimi`)
```json
// İstek Parametresi
{ "hayvanAdi": "Pamuk" }

// Örnek Yanıt
"Pamuk için kayıtlı aşı takvimi: Kuduz Aşısı (Yapıldı: 10.05.2026, Sonraki Doz: 10.05.2027)."
```

### MCP Inspector Canlı Test Ekran Görüntüsü

![MCP Inspector Testi](docs/images/mcp-inspector.png)

---

## 🖼️ Uygulama Ekran Görüntüleri

### Ana Sayfa
![Ana Sayfa](docs/images/anasayfa.png)

### Hasta Kartı ve Aşı Geçmişi
![Hasta Kartı ve Aşı Geçmişi](docs/images/hasta-detay.png)

### Randevu Yönetimi
![Randevu Yönetimi](docs/images/randevular.png)

### Admin Paneli ve Ciro Raporu
![Admin Paneli](docs/images/admin-panel.png)

### Site İçi Yapay Zekâ Sohbet Asistanı
![Klinik AI Asistanı](docs/images/ai-chatbot.png)