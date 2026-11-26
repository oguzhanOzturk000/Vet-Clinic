using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vet_Clinic.ViewModels;

public class RandevuFormVM
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    [Required(ErrorMessage = "Lütfen bir evcil hayvan seçin.")]
    public int? EvcilHayvanId { get; set; }

    [Display(Name = "Hizmet")]
    [Required(ErrorMessage = "Lütfen bir hizmet seçin.")]
    public int? HizmetId { get; set; }

    [Display(Name = "Veteriner Hekim")]
    [Required(ErrorMessage = "Lütfen bir veteriner hekim seçin.")]
    public int? VeterinerId { get; set; }

    [Display(Name = "Randevu Tarih ve Saati")]
    [Required(ErrorMessage = "{0} zorunludur.")]
    public DateTime? RandevuTarihi { get; set; } = DateTime.Now.Date.AddDays(1).AddHours(10);

    [ValidateNever]
    public List<SelectListItem> EvcilHayvanlar { get; set; } = new();

    [ValidateNever]
    public List<SelectListItem> Hizmetler { get; set; } = new();

    [ValidateNever]
    public List<SelectListItem> Veterinerler { get; set; } = new();
}