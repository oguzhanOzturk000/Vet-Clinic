using Vet_Clinic.Models;

namespace Vet_Clinic.Services;

public record RandevuIslemSonucu(bool Basarili, string Mesaj, Randevu? Randevu = null);

public interface IRandevuServisi
{
    Task<RandevuIslemSonucu> OlusturAsync(int evcilHayvanId, int veterinerId, int hizmetId, DateTime randevuTarihi);
    Task<RandevuIslemSonucu> GuncelleAsync(int id, int evcilHayvanId, int veterinerId, int hizmetId, DateTime randevuTarihi);
    Task<RandevuIslemSonucu> DurumGuncelleAsync(int id, RandevuDurumu yeniDurum, string? muayeneNotu = null);
    Task<RandevuIslemSonucu> SilAsync(int id);
}