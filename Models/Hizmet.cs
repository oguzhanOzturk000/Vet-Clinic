using System.ComponentModel.DataAnnotations;

namespace Vet_Clinic.Models;

public class Hizmet
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Aciklama { get; set; }

    // Çakışma hesabında kullanılacak dakika cinsinden süre
    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }

    // İlişkiler
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}