using System.ComponentModel.DataAnnotations;

namespace Vet_Clinic.ViewModels;

public class GirisVM
{
    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yazın.")]
    public string Eposta { get; set; } = string.Empty;

    [Display(Name = "Parola")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    [DataType(DataType.Password)]
    public string Parola { get; set; } = string.Empty;

    [Display(Name = "Beni Hatırla")]
    public bool BeniHatirla { get; set; }
}