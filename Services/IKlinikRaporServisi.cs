using Vet_Clinic.DTOs;

namespace Vet_Clinic.Services;

public record AsiTakvimiSorguSonucu(
    bool Bulundu,
    bool Yetkili,
    AsiTakvimiDto? Veri = null,
    string? HataMesaji = null
);

public record UygunHekimSorguSonucu(
    bool Basarili,
    string? HataMesaji,
    List<UygunHekimDto> Hekimler
);

public record HayvanAramaSonucu(
    bool Bulundu,
    string? HataMesaji,
    int? EvcilHayvanId = null,
    string? EvcilHayvanAdi = null
);

public interface IKlinikRaporServisi
{
    Task<List<VeterinerDto>> TumVeterinerleriGetirAsync(string? uzmanlik = null, int? hizmetId = null);
    Task<UygunHekimSorguSonucu> UygunHekimleriGetirAsync(int hizmetId, DateOnly tarih);
    Task<AsiTakvimiSorguSonucu> AsiTakvimiGetirAsync(int evcilHayvanId, string? aktifKullaniciId, bool yetkiliPersonelMi);
    Task<List<HizmetCiroRaporuDto>> HizmetCiroRaporuGetirAsync();
    Task<RandevuOzetDto?> RandevuOzetGetirAsync(int randevuId);

    // MCP ve Chatbot için ortak sorgular
    Task<List<HizmetOzetDto>> TumHizmetleriGetirAsync();
    Task<List<EvcilHayvanOzetDto>> KullaniciHayvanlariniGetirAsync(string? aktifKullaniciId, bool yetkiliPersonelMi);
    Task<HayvanAramaSonucu> HayvanBulAdIleAsync(string hayvanAdi, string? aktifKullaniciId, bool yetkiliPersonelMi);
    Task<AsiTakvimiSorguSonucu> AsiTakvimiGetirAdIleAsync(string hayvanAdi, string? aktifKullaniciId, bool yetkiliPersonelMi);
    Task<List<RandevuOzetDto>> KullaniciRandevulariniGetirAsync(string? aktifKullaniciId, bool adminMi, bool veterinerMi);
}