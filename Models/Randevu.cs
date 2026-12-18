using System.ComponentModel.DataAnnotations;

namespace Vet_Clinic.Models;

public class Randevu
{
    public int Id { get; set; }

    public DateTime RandevuTarihi { get; set; }

    // Randevu alındığı andaki süre ve ücret bilgisini saklar
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(1000)]
    public string? MuayeneNotu { get; set; }

    // Foreign Keys & Navigation Properties
    public int? EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    // Evcil hayvan silinse bile tamamlanan/iptal edilen kayıtlarda hasta bilgisini korur
    [StringLength(120)]
    public string? SilinenHayvanAdi { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }
}