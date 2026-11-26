using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vet_Clinic.ViewModels;

public class AsiKaydiFormVM : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    [Required(ErrorMessage = "Lütfen bir evcil hayvan seçin.")]
    public int? EvcilHayvanId { get; set; }

    [Display(Name = "Aşı Adı")]
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "{0} en az {2}, en fazla {1} karakter olmalıdır.")]
    public string AsiAdi { get; set; } = string.Empty;

    [Display(Name = "Yapıldığı Tarih")]
    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    public DateOnly? YapildigiTarih { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Sonraki Doz Tarihi (İsteğe Bağlı)")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [ValidateNever]
    public List<SelectListItem> EvcilHayvanlar { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (YapildigiTarih.HasValue && SonrakiDozTarihi.HasValue && SonrakiDozTarihi <= YapildigiTarih)
        {
            yield return new ValidationResult(
                "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.",
                new[] { nameof(SonrakiDozTarihi) });
        }
    }
}