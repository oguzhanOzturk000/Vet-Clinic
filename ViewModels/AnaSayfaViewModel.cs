using Vet_Clinic.DTOs;
using Vet_Clinic.Models;

namespace Vet_Clinic.ViewModels;

public class AnaSayfaViewModel
{
    public KlinikAyarlari Klinik { get; set; } = new();
    public List<HizmetOzetDto> Hizmetler { get; set; } = [];
    public List<VeterinerDto> Veterinerler { get; set; } = [];
    public int ToplamHizmetSayisi { get; set; }
    public int ToplamVeterinerSayisi { get; set; }
}