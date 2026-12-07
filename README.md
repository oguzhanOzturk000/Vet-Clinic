# 🐾 Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası / Adı Soyadı:** B231210071 - Oğuzhan Öztürk
* **Ders Grubu:** 1B
* **GitHub Deposu:** https://github.com/oguzhanOzturk000/Vet-Clinic

---

## 📌 Proje Hakkında
Bu proje, 2026-2027 Güz Dönemi Web Programlama dersi kapsamında **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistem; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını, evcil hayvanların muayene ve aşı geçmişini ve hayvan sahiplerinin randevu süreçlerini dijital ortamda yönetmeyi amaçlamaktadır. Ayrıca uygulama, barındırdığı **MCP (Model Context Protocol)** sunucusu sayesinde yapay zekâ asistanlarının yetkilendirilmiş kullanıcı verilerine güvenli bir şekilde erişebilmesini sağlamaktadır.

---

## 🛠️ Kullanılan Teknolojiler
* **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
* **Veritabanı & ORM:** [SQL Server / PostgreSQL / SQLite], Entity Framework Core (Code First & Migrations), LINQ
* **Kimlik Doğrulama ve Yetkilendirme:** ASP.NET Core Identity (Rol Bazlı Yetkilendirme: Admin, Veteriner, Üye)
* **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (MCP C# SDK)
* **Frontend:** HTML5, CSS3, Bootstrap 5, JavaScript, jQuery

---

## ✨ Temel Özellikler (Planlanan & Tamamlanan)
- [x] Temel varlıklar için (Hizmet, Veteriner, Evcil Hayvan, Aşı Kaydı, Randevu) tam CRUD işlemleri
- [x] İstemci (Client-Side) ve Sunucu (Server-Side) tarafı form doğrulamaları (Validation)
- [x] Rol bazlı yetkilendirme (Admin, Veteriner, Üye) ve veri izolasyonu
- [ ] Admin yönetim paneli
- [x] Veteriner randevu onay/red ve muayene notu giriş ekranları
- [x] LINQ sorguları kullanan REST API uç noktaları
- [ ] Yetkilendirme ile korunan en az 3 araçlı MCP Sunucusu

---

## 🗄️ Veritabanı Modeli (ER Diyagramı)
```mermaid
erDiagram
    Hizmet ||--o{ Randevu : "içerir"
    Veteriner ||--o{ Randevu : "bakar"
    EvcilHayvan ||--o{ Randevu : "alır"
    EvcilHayvan ||--o{ AsiKaydi : "sahiptir"
    Veteriner }o--o{ Hizmet : "verebilir"

    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        time MesaiBaslangic
        time MesaiBitis
        string KullaniciId
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
        string SahipId
    }
    AsiKaydi {
        int Id PK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
        int EvcilHayvanId FK
    }
    Randevu {
        int Id PK
        datetime RandevuTarihi
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
    }
```

## 🔌 REST API Uç Noktaları

Tüm API uçları veritabanı entity'leri yerine DTO (`record`) döndürür ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`) kullanır.

| Metot | Uç Nokta | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinerler?uzmanlik=&hizmetId=` | Herkese Açık | Veteriner hekimleri LINQ ile filtreleyerek listeler |
| `GET` | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-10` | Herkese Açık | Seçilen tarih ve hizmet için müsait hekimleri ve boş saat dilimlerini döner |
| `GET` | `/api/raporlar/asi-takvimi/{hayvanId}` | Giriş Zorunlu (IDOR Korumalı) | Evcil hayvanın geçmiş ve yaklaşan aşılarını listeler |
| `GET` | `/api/raporlar/hizmet-ciro` | `Admin` | Hizmet türüne göre randevu sayısı ve toplam ciro raporunu üretir |
| `GET` | `/api/randevular/{id}` | Giriş Zorunlu (IDOR Korumalı) | Tekil randevu özet bilgisini döner |
| `POST` | `/api/randevular` | Giriş Zorunlu | `IRandevuServisi` üzerinden mesai ve çakışma kontrollü yeni randevu oluşturur (`201 Created`) |

### Örnek İstek ve Yanıtlar

**1. Uygun Hekim ve Saat Sorgulama**
```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-10

Yanıt (200 OK):
JSON

[
  {
    "veterinerId": 1,
    "adSoyad": "Dr. Ahmet Yılmaz",
    "uzmanlikAlani": "Genel Veterinerlik",
    "mesaiAraligi": "09:00 - 17:00",
    "uygunSaatler": ["09:00", "09:30", "10:00", "10:30", "11:00"]
  }
]
```
**2. Randevu Oluşturma**
```
HTTP

POST /api/randevular
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "veterinerId": 1,
  "hizmetId": 1,
  "randevuTarihi": "2026-12-11T10:00:00"
}

Başarılı Yanıt (201 Created):
JSON

{
  "id": 5,
  "randevuTarihi": "2026-12-11T10:00:00",
  "sureDakika": 30,
  "ucret": 500.00,
  "durum": "Bekliyor",
  "evcilHayvanAdi": "Pamuk",
  "veterinerAdi": "Dr. Ahmet Yılmaz",
  "hizmetAdi": "Genel Muayene"
}

Çakışma Durumunda Yanıt (400 Bad Request):
JSON

{
  "mesaj": "Dr. Ahmet Yılmaz bu saatte dolu (10:00 - 10:30 arasında başka bir randevusu var)."
}
```
---

## 🤖 MCP (Model Context Protocol) Araçları
*(Uygulamanın sunduğu en az 3 MCP aracı, işlevleri ve MCP Inspector üzerinden yapılan çağrıların ekran görüntüleri buraya eklenecektir.)*

---

## 📸 Ekran Görüntüleri
*(Uygulamanın arayüz, admin paneli ve temel akış ekran görüntüleri buraya eklenecektir.)*

---

## 🚀 Kurulum ve Çalıştırma
1. Depoyu klonlayın:
   ```bash
   git clone https://github.com/oguzhanOzturk000/Vet-Clinic