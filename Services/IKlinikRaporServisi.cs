using Vet_Clinic.DTOs;

namespace Vet_Clinic.Services;

public record AsiTakvimiSorguSonucu(
    bool Bulundu,
    bool Yetkili,
    AsiTakvimiDto? Veri = null
);

public record UygunHekimSorguSonucu(
    bool Basarili,
    string? HataMesaji,
    List<UygunHekimDto> Hekimler
);

public interface IKlinikRaporServisi
{
    Task<List<VeterinerDto>> TumVeterinerleriGetirAsync(string? uzmanlik = null, int? hizmetId = null);
    Task<UygunHekimSorguSonucu> UygunHekimleriGetirAsync(int hizmetId, DateOnly tarih);
    Task<AsiTakvimiSorguSonucu> AsiTakvimiGetirAsync(int evcilHayvanId, string? aktifKullaniciId, bool yetkiliPersonelMi);
    Task<List<HizmetCiroRaporuDto>> HizmetCiroRaporuGetirAsync();
    Task<RandevuOzetDto?> RandevuOzetGetirAsync(int randevuId);
}