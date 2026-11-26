using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vet_Clinic.ViewModels;

public class VeterinerFormVM : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Ad Soyad")]
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} en az {2}, en fazla {1} karakter olmalıdır.")]
    public string AdSoyad { get; set; } = string.Empty;

    [Display(Name = "Uzmanlık Alanı")]
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "{0} en az {2}, en fazla {1} karakter olmalıdır.")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [Display(Name = "Mesai Başlangıç")]
    [Required(ErrorMessage = "{0} saati zorunludur.")]
    public TimeOnly? MesaiBaslangic { get; set; } = new TimeOnly(9, 0);

    [Display(Name = "Mesai Bitiş")]
    [Required(ErrorMessage = "{0} saati zorunludur.")]
    public TimeOnly? MesaiBitis { get; set; } = new TimeOnly(17, 0);

    // Formdan işaretlenen hizmetlerin ID'leri buraya bağlanır
    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SeciliHizmetIdler { get; set; } = new();

    // Checkbox listesini çizmek için sunucudan gönderilir, doğrulamaya girmez
    [ValidateNever]
    public List<SelectListItem> TumHizmetler { get; set; } = new();

    // Birden çok alana bakan kural (IValidatableObject)
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MesaiBaslangic.HasValue && MesaiBitis.HasValue && MesaiBitis <= MesaiBaslangic)
        {
            yield return new ValidationResult(
                "Mesai bitiş saati, başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(MesaiBitis) });
        }
    }
}