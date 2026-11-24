using System.ComponentModel.DataAnnotations;

namespace Vet_Clinic.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string UzmanlikAlani { get; set; } = string.Empty; // Örn: Küçük Hayvan, Cerrahi

    // Hekimin günlük müsaitlik aralığı (Örn: 09:00 - 17:00)
    public TimeOnly MesaiBaslangic { get; set; } = new TimeOnly(9, 0);
    public TimeOnly MesaiBitis { get; set; } = new TimeOnly(17, 0);

    // Faz 4'te Identity kullanıcısına bağlamak için
    public string? KullaniciId { get; set; }

    // İlişkiler (Çoka-çok: Bir hekim birden fazla hizmet verebilir)
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}