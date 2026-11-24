using System.ComponentModel.DataAnnotations;

namespace Vet_Clinic.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Ad { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Tur { get; set; } = string.Empty; // Kedi, Köpek, Kuş vb.

    [StringLength(80)]
    public string? Irk { get; set; }

    public DateOnly? DogumTarihi { get; set; }

    public decimal Kilo { get; set; }

    [StringLength(250)]
    public string? FotografYolu { get; set; }

    // Hayvan sahibinin Identity User Id'si (Veri izolasyonu için kritik)
    [Required]
    public string SahipId { get; set; } = string.Empty;

    // İlişkiler
    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}