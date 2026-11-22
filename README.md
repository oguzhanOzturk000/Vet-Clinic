# 🐾 Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası / Adı Soyadı:** [Öğrenci Numaran] - [Adın Soyadın]
* **Ders Grubu:** [Örn: 1A / 2B]
* **GitHub Deposu:** [https://github.com/kullaniciadin/proje-adin](https://github.com/kullaniciadin/proje-adin)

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
- [ ] Temel varlıklar için (Hizmet, Veteriner, Evcil Hayvan, Aşı Kaydı, Randevu) tam CRUD işlemleri
- [ ] İstemci (Client-Side) ve Sunucu (Server-Side) tarafı form doğrulamaları (Validation)
- [ ] Rol bazlı yetkilendirme (Admin, Veteriner, Üye) ve veri izolasyonu
- [ ] Admin yönetim paneli
- [ ] Veteriner randevu onay/red ve muayene notu giriş ekranları
- [ ] LINQ sorguları kullanan REST API uç noktaları
- [ ] Yetkilendirme ile korunan en az 3 araçlı MCP Sunucusu

---

## 🗄️ Veritabanı Modeli (ER Diyagramı)
*(Proje geliştirme sürecinde oluşturulan ER diyagramı ve tablo ilişkileri buraya eklenecektir.)*

---

## 🔌 REST API Uç Noktaları
*(Proje geliştirme sürecinde eklenen API endpoint'leri ve örnek JSON istek/yanıt çıktıları buraya eklenecektir.)*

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
   git clone [https://github.com/kullaniciadin/proje-adin.git](https://github.com/kullaniciadin/proje-adin.git)