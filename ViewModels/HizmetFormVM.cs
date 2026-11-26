using System.ComponentModel.DataAnnotations;

namespace Vet_Clinic.ViewModels;

public class HizmetFormVM
{
    public int Id { get; set; }

    [Display(Name = "Hizmet Adı")]
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} en az {2}, en fazla {1} karakter olmalıdır.")]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Açıklama")]
    [StringLength(300, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    public string? Aciklama { get; set; }

    [Display(Name = "Süre (Dakika)")]
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Range(5, 480, ErrorMessage = "{0} {1} ile {2} dakika arasında olmalıdır.")]
    public int? SureDakika { get; set; }

    [Display(Name = "Ücret (TL)")]
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [Range(0, 100000, ErrorMessage = "{0} {1} ile {2} TL arasında olmalıdır.")]
    public decimal? Ucret { get; set; }
}