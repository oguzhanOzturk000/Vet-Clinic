using Vet_Clinic.DTOs;

namespace Vet_Clinic.ViewModels;

public class AnaSayfaViewModel
{
    public List<HizmetOzetDto> Hizmetler { get; set; } = [];
    public List<VeterinerDto> Veterinerler { get; set; } = [];
    public int ToplamHizmetSayisi { get; set; }
    public int ToplamVeterinerSayisi { get; set; }
}