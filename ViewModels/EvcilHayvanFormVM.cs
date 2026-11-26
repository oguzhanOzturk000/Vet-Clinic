using System.ComponentModel.DataAnnotations;

namespace Vet_Clinic.ViewModels;

public class EvcilHayvanFormVM : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan Adı")]
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "{0} en az {2}, en fazla {1} karakter olmalıdır.")]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Tür")]
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string Tur { get; set; } = string.Empty; // Kedi, Köpek, Kuş vb.

    [Display(Name = "Irk")]
    [StringLength(80, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Irk { get; set; }

    [Display(Name = "Doğum Tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Display(Name = "Kilo (kg)")]
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Range(0.1, 200, ErrorMessage = "{0} {1} ile {2} kg arasında olmalıdır.")]
    public decimal? Kilo { get; set; }

    [Display(Name = "Fotoğraf (İsteğe Bağlı)")]
    public IFormFile? Fotograf { get; set; }

    // Düzenleme ekranında mevcut fotoğrafı göstermek için
    public string? MevcutFotografYolu { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DogumTarihi.HasValue && DogumTarihi.Value > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult(
                "Doğum tarihi bugünden ileri bir tarih olamaz.",
                new[] { nameof(DogumTarihi) });
        }
    }
}