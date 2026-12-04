using System.ComponentModel.DataAnnotations;

namespace Vet_Clinic.ViewModels;

public class KayitVM
{
    [Display(Name = "Ad Soyad")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} {2}–{1} karakter olmalıdır.")]
    public string AdSoyad { get; set; } = string.Empty;

    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yazın.")]
    public string Eposta { get; set; } = string.Empty;

    [Display(Name = "Parola")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    public string Parola { get; set; } = string.Empty;

    [Display(Name = "Parola Tekrar")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [Compare(nameof(Parola), ErrorMessage = "Parolalar aynı değil.")]
    [DataType(DataType.Password)]
    public string ParolaTekrar { get; set; } = string.Empty;
}