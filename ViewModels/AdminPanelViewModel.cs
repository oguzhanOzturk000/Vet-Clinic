using Vet_Clinic.DTOs;
using Vet_Clinic.Models;

namespace Vet_Clinic.ViewModels;

public class AdminPanelViewModel
{
    public KlinikAyarlari KlinikAyarlari { get; set; } = new();
    public int ToplamUyeSayisi { get; set; }
    public int ToplamVeterinerSayisi { get; set; }
    public int ToplamEvcilHayvanSayisi { get; set; }
    public int ToplamHizmetSayisi { get; set; }
    public int BekleyenRandevuSayisi { get; set; }
    public int OnayliRandevuSayisi { get; set; }
    public int TamamlananRandevuSayisi { get; set; }
    public decimal ToplamCiro { get; set; }

    public List<HizmetCiroRaporuDto> HizmetCiroRaporu { get; set; } = [];
    public List<BekleyenRandevuSatiri> BekleyenRandevular { get; set; } = [];
    public List<YaklasanAsiSatiri> YaklasanAsilar { get; set; } = [];
}

public record BekleyenRandevuSatiri(
    int Id,
    DateTime RandevuTarihi,
    string EvcilHayvanAdi,
    string SahipAdi,
    string VeterinerAdi,
    string HizmetAdi,
    decimal Ucret
);

public record YaklasanAsiSatiri(
    int AsiId,
    string EvcilHayvanAdi,
    string AsiAdi,
    DateOnly SonrakiDozTarihi
);