using System.ComponentModel.DataAnnotations;

namespace Vet_Clinic.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string AsiAdi { get; set; } = string.Empty;

    public DateOnly YapildigiTarih { get; set; }

    public DateOnly? SonrakiDozTarihi { get; set; }

    // Foreign Key & Navigation Property
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }
}