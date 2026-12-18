using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Data;
using Vet_Clinic.Models;

namespace Vet_Clinic.Services;

public class RandevuServisi : IRandevuServisi
{
    private readonly AppDbContext _context;
    private readonly IKlinikAyarServisi _klinikAyarServisi;

    public RandevuServisi(AppDbContext context, IKlinikAyarServisi klinikAyarServisi)
    {
        _context = context;
        _klinikAyarServisi = klinikAyarServisi;
    }

    public async Task<RandevuIslemSonucu> OlusturAsync(int evcilHayvanId, int veterinerId, int hizmetId, DateTime randevuTarihi)
    {
        var kontrol = await UygunlukKontrolEtAsync(evcilHayvanId, veterinerId, hizmetId, randevuTarihi, haricRandevuId: null);
        if (!kontrol.Basarili)
        {
            return new RandevuIslemSonucu(false, kontrol.HataMesaji!);
        }

        var yeniRandevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            RandevuTarihi = randevuTarihi,
            SureDakika = kontrol.Hizmet!.SureDakika,
            Ucret = kontrol.Hizmet!.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _context.Randevular.Add(yeniRandevu);
        await _context.SaveChangesAsync();

        return new RandevuIslemSonucu(true, "Randevu 'Bekliyor' durumunda oluşturuldu.", yeniRandevu);
    }

    public async Task<RandevuIslemSonucu> GuncelleAsync(int id, int evcilHayvanId, int veterinerId, int hizmetId, DateTime randevuTarihi)
    {
        var randevu = await _context.Randevular.FindAsync(id);
        if (randevu is null)
        {
            return new RandevuIslemSonucu(false, "Randevu bulunamadı.");
        }

        var kontrol = await UygunlukKontrolEtAsync(evcilHayvanId, veterinerId, hizmetId, randevuTarihi, haricRandevuId: id);
        if (!kontrol.Basarili)
        {
            return new RandevuIslemSonucu(false, kontrol.HataMesaji!);
        }

        randevu.EvcilHayvanId = evcilHayvanId;
        randevu.VeterinerId = veterinerId;
        randevu.HizmetId = hizmetId;
        randevu.RandevuTarihi = randevuTarihi;
        randevu.SureDakika = kontrol.Hizmet!.SureDakika;
        randevu.Ucret = kontrol.Hizmet!.Ucret;

        await _context.SaveChangesAsync();

        return new RandevuIslemSonucu(true, "Randevu başarıyla güncellendi.", randevu);
    }

    public async Task<RandevuIslemSonucu> DurumGuncelleAsync(int id, RandevuDurumu yeniDurum, string? muayeneNotu = null)
    {
        if (!Enum.IsDefined(typeof(RandevuDurumu), yeniDurum))
        {
            return new RandevuIslemSonucu(false, "Geçersiz randevu durumu seçildi.");
        }

        if (muayeneNotu is not null && muayeneNotu.Trim().Length > 1000)
        {
            return new RandevuIslemSonucu(false, "Muayene notu en fazla 1000 karakter olabilir.");
        }

        var randevu = await _context.Randevular.FindAsync(id);
        if (randevu is null)
        {
            return new RandevuIslemSonucu(false, "Randevu bulunamadı.");
        }

        if (randevu.EvcilHayvanId is null)
        {
            return new RandevuIslemSonucu(false, "Evcil hayvan kaydı silindiği için bu randevu tamamen kilitlidir ve üzerinde değişiklik yapılamaz.");
        }

        if ((randevu.Durum == RandevuDurumu.Reddedildi || randevu.Durum == RandevuDurumu.IptalEdildi)
            && yeniDurum != randevu.Durum)
        {
            var mevcutDurumAd = randevu.Durum == RandevuDurumu.Reddedildi ? "Reddedildi" : "İptal Edildi";
            return new RandevuIslemSonucu(false,
                $"'{mevcutDurumAd}' durumundaki bir randevu tekrar aktif edilemez. Gerekirse yeni randevu oluşturulmalıdır.");
        }

        randevu.Durum = yeniDurum;
        if (muayeneNotu is not null)
        {
            randevu.MuayeneNotu = muayeneNotu.Trim();
        }

        await _context.SaveChangesAsync();

        return new RandevuIslemSonucu(true, $"Randevu durumu '{yeniDurum}' olarak güncellendi.", randevu);
    }

    public async Task<RandevuIslemSonucu> SilAsync(int id)
    {
        var randevu = await _context.Randevular.FindAsync(id);
        if (randevu is null)
        {
            return new RandevuIslemSonucu(false, "Randevu bulunamadı.");
        }

        _context.Randevular.Remove(randevu);
        await _context.SaveChangesAsync();

        return new RandevuIslemSonucu(true, "Randevu silindi.");
    }

    private async Task<(bool Basarili, string? HataMesaji, Hizmet? Hizmet)> UygunlukKontrolEtAsync(
        int evcilHayvanId, int veterinerId, int hizmetId, DateTime randevuTarihi, int? haricRandevuId)
    {
        if (randevuTarihi < DateTime.Now)
        {
            return (false, "Geçmiş bir tarih veya saat için randevu oluşturulamaz.", null);
        }

        var hayvanVarMi = await _context.EvcilHayvanlar.AnyAsync(e => e.Id == evcilHayvanId);
        if (!hayvanVarMi)
        {
            return (false, "Seçilen evcil hayvan bulunamadı.", null);
        }

        var hizmet = await _context.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null)
        {
            return (false, "Seçilen hizmet bulunamadı.", null);
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        if (veteriner is null)
        {
            return (false, "Seçilen veteriner hekim bulunamadı.", null);
        }

        // Hekim bu hizmeti veriyor mu?
        if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
        {
            return (false, $"{veteriner.AdSoyad} seçilen '{hizmet.Ad}' hizmetini vermemektedir.", null);
        }

        // Klinik çalışma günleri, çalışma saatleri ve hekim mesai saatleri kontrolü (hizmet süresi dahil)
        var klinik = _klinikAyarServisi.Getir();
        if (!klinik.GunAcikMi(randevuTarihi.DayOfWeek))
        {
            return (false,
                $"{klinik.KlinikAdi} {KlinikAyarlari.GunAdiGetir(randevuTarihi.DayOfWeek)} günleri kapalıdır (Çalışma günleri: {klinik.CalismaGunleri}).",
                null);
        }

        var yeniBaslangic = randevuTarihi;
        var yeniBitis = randevuTarihi.AddMinutes(hizmet.SureDakika);

        var baslangicSaat = TimeOnly.FromDateTime(yeniBaslangic);
        var bitisSaat = TimeOnly.FromDateTime(yeniBitis);

        if (yeniBitis.Date != yeniBaslangic.Date ||
            baslangicSaat < klinik.AcilisSaati ||
            bitisSaat > klinik.KapanisSaati)
        {
            return (false,
                $"{klinik.KlinikAdi} yalnızca {klinik.AcilisSaati:HH:mm} - {klinik.KapanisSaati:HH:mm} saatleri arasında hizmet vermektedir (Hizmet süresi: {hizmet.SureDakika} dk).",
                null);
        }

        if (baslangicSaat < veteriner.MesaiBaslangic ||
            bitisSaat > veteriner.MesaiBitis)
        {
            return (false,
                $"{veteriner.AdSoyad} yalnızca {veteriner.MesaiBaslangic:HH:mm} - {veteriner.MesaiBitis:HH:mm} saatleri arasında çalışmaktadır (Hizmet süresi: {hizmet.SureDakika} dk).",
                null);
        }

        // Aynı gündeki diğer (reddedilmemiş) randevularla çakışma kontrolü
        var gunBaslangic = yeniBaslangic.Date;
        var gunBitis = gunBaslangic.AddDays(1);

        var hekiminRandevulari = await _context.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId
                        && r.Durum != RandevuDurumu.Reddedildi
                        && r.Durum != RandevuDurumu.IptalEdildi
                        && r.RandevuTarihi >= gunBaslangic
                        && r.RandevuTarihi < gunBitis
                        && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value))
            .ToListAsync();

        var cakisan = hekiminRandevulari.FirstOrDefault(r =>
        {
            var mevcutBaslangic = r.RandevuTarihi;
            var mevcutBitis = r.RandevuTarihi.AddMinutes(r.SureDakika);
            return mevcutBaslangic < yeniBitis && yeniBaslangic < mevcutBitis;
        });

        if (cakisan is not null)
        {
            var cakisanBitis = cakisan.RandevuTarihi.AddMinutes(cakisan.SureDakika);
            return (false,
                $"{veteriner.AdSoyad} bu saatte dolu ({cakisan.RandevuTarihi:HH:mm} - {cakisanBitis:HH:mm} arasında başka bir randevusu var).",
                null);
        }

        return (true, null, hizmet);
    }
}