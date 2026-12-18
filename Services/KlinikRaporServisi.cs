using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Data;
using Vet_Clinic.DTOs;
using Vet_Clinic.Models;

namespace Vet_Clinic.Services;

public class KlinikRaporServisi : IKlinikRaporServisi
{
    private readonly AppDbContext _context;
    private readonly IKlinikAyarServisi _klinikAyarServisi;

    public KlinikRaporServisi(AppDbContext context, IKlinikAyarServisi klinikAyarServisi)
    {
        _context = context;
        _klinikAyarServisi = klinikAyarServisi;
    }

    // 1. Tüm veterinerleri LINQ ile isteğe bağlı uzmanlık veya hizmet filtresiyle getir
    public async Task<List<VeterinerDto>> TumVeterinerleriGetirAsync(string? uzmanlik = null, int? hizmetId = null)
    {
        var sorgu = _context.Veterinerler
            .Include(v => v.Hizmetler)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var aranan = uzmanlik.Trim().ToLower();
            sorgu = sorgu.Where(v => v.UzmanlikAlani.ToLower().Contains(aranan));
        }

        if (hizmetId.HasValue)
        {
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));
        }

        var veterinerler = await sorgu
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        return veterinerler.Select(v => new VeterinerDto(
            v.Id,
            v.AdSoyad,
            v.UzmanlikAlani,
            v.MesaiBaslangic.ToString("HH:mm"),
            v.MesaiBitis.ToString("HH:mm"),
            v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList()
        )).ToList();
    }

    // 2. Belirli bir tarihte, seçilen hizmet için uygun hekimleri ve boş saat dilimlerini getir
    public async Task<UygunHekimSorguSonucu> UygunHekimleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (tarih < bugun)
        {
            return new UygunHekimSorguSonucu(false, "Geçmiş bir tarih için uygunluk sorgulanamaz.", []);
        }

        var klinik = _klinikAyarServisi.Getir();
        if (!klinik.GunAcikMi(tarih.DayOfWeek))
        {
            return new UygunHekimSorguSonucu(
                false,
                $"{klinik.KlinikAdi} {KlinikAyarlari.GunAdiGetir(tarih.DayOfWeek)} günleri kapalıdır (Çalışma günleri: {klinik.CalismaGunleri}).",
                []);
        }

        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet is null)
        {
            return new UygunHekimSorguSonucu(false, "Seçilen hizmet bulunamadı.", []);
        }

        var veterinerler = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .AsNoTracking()
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBitis = gunBaslangic.AddDays(1);

        var veterinerIdler = veterinerler.Select(v => v.Id).ToList();

        var gunlukRandevular = await _context.Randevular
            .AsNoTracking()
            .Where(r => veterinerIdler.Contains(r.VeterinerId)
                        && r.Durum != RandevuDurumu.Reddedildi
                        && r.Durum != RandevuDurumu.IptalEdildi
                        && r.RandevuTarihi >= gunBaslangic
                        && r.RandevuTarihi < gunBitis)
            .ToListAsync();

        var suAn = DateTime.Now;
        var sonucListesi = new List<UygunHekimDto>();

        foreach (var vet in veterinerler)
        {
            var hekimRandevulari = gunlukRandevular
                .Where(r => r.VeterinerId == vet.Id)
                .ToList();

            var uygunSaatler = new List<string>();
            var baslangicSiniri = vet.MesaiBaslangic > klinik.AcilisSaati ? vet.MesaiBaslangic : klinik.AcilisSaati;
            var bitisSiniri = vet.MesaiBitis < klinik.KapanisSaati ? vet.MesaiBitis : klinik.KapanisSaati;
            var adaySaat = baslangicSiniri;

            // Klinik çalışma saatleri ve hekim mesaisi içinde 30 dakikalık periyotlarla boş saatleri tara
            while (adaySaat.AddMinutes(hizmet.SureDakika) <= bitisSiniri
                   && adaySaat.AddMinutes(hizmet.SureDakika) > adaySaat)
            {
                var slotBaslangic = tarih.ToDateTime(adaySaat);
                var slotBitis = slotBaslangic.AddMinutes(hizmet.SureDakika);

                bool gecmisSaatMi = slotBaslangic <= suAn;
                bool cakisiyorMu = hekimRandevulari.Any(r =>
                {
                    var rBaslangic = r.RandevuTarihi;
                    var rBitis = r.RandevuTarihi.AddMinutes(r.SureDakika);
                    return rBaslangic < slotBitis && slotBaslangic < rBitis;
                });

                if (!gecmisSaatMi && !cakisiyorMu)
                {
                    uygunSaatler.Add(adaySaat.ToString("HH:mm"));
                }

                var sonraki = adaySaat.AddMinutes(30);
                if (sonraki <= adaySaat) break; // Gece yarısı taşma koruması
                adaySaat = sonraki;
            }

            if (uygunSaatler.Any())
            {
                sonucListesi.Add(new UygunHekimDto(
                    vet.Id,
                    vet.AdSoyad,
                    vet.UzmanlikAlani,
                    $"{vet.MesaiBaslangic:HH:mm} - {vet.MesaiBitis:HH:mm}",
                    uygunSaatler
                ));
            }
        }

        return new UygunHekimSorguSonucu(true, null, sonucListesi);
    }

    // 3. Bir evcil hayvanın aşı geçmişini ve yaklaşan aşılarını getir (IDOR korumalı)
    public async Task<AsiTakvimiSorguSonucu> AsiTakvimiGetirAsync(
        int evcilHayvanId, string? aktifKullaniciId, bool yetkiliPersonelMi)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId);

        if (hayvan is null)
        {
            return new AsiTakvimiSorguSonucu(Bulundu: false, Yetkili: true);
        }

        if (!yetkiliPersonelMi && hayvan.SahipId != aktifKullaniciId)
        {
            return new AsiTakvimiSorguSonucu(Bulundu: true, Yetkili: false);
        }

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var gecmisAsilar = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiKaydiDto(
                a.Id,
                a.AsiAdi,
                a.YapildigiTarih,
                a.SonrakiDozTarihi,
                a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= bugun
            ))
            .ToList();

        var yaklasanAsilar = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiKaydiDto(
                a.Id,
                a.AsiAdi,
                a.YapildigiTarih,
                a.SonrakiDozTarihi,
                true
            ))
            .ToList();

        var dto = new AsiTakvimiDto(
            hayvan.Id,
            hayvan.Ad,
            hayvan.Tur,
            gecmisAsilar,
            yaklasanAsilar
        );

        return new AsiTakvimiSorguSonucu(Bulundu: true, Yetkili: true, Veri: dto);
    }

    // 4. Hizmet türüne göre randevu sayısı ve ciro raporu (LINQ projeksiyonu)
    public async Task<List<HizmetCiroRaporuDto>> HizmetCiroRaporuGetirAsync()
{
    var veriler = await _context.Hizmetler
        .AsNoTracking()
        .Select(h => new
        {
            h.Id,
            h.Ad,
            ToplamRandevuSayisi = h.Randevular.Count(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi),
            TamamlananRandevuSayisi = h.Randevular.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
            ToplamCiro = h.Randevular
                .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                .Sum(r => (decimal?)r.Ucret) ?? 0m
        })
        .ToListAsync();

    return veriler
        .OrderByDescending(x => x.ToplamCiro)
        .ThenBy(x => x.Ad)
        .Select(x => new HizmetCiroRaporuDto(
            x.Id,
            x.Ad,
            x.ToplamRandevuSayisi,
            x.TamamlananRandevuSayisi,
            x.ToplamCiro))
        .ToList();
    }

    // 5. Oluşturulan tek bir randevunun özet DTO'sunu getir
    public async Task<RandevuOzetDto?> RandevuOzetGetirAsync(int randevuId)
    {
        return await _context.Randevular
            .AsNoTracking()
            .Where(r => r.Id == randevuId)
            .Select(r => new RandevuOzetDto(
                r.Id,
                r.RandevuTarihi,
                r.SureDakika,
                r.Ucret,
                r.Durum.ToString(),
                r.EvcilHayvan != null ? r.EvcilHayvan.Ad : (r.SilinenHayvanAdi ?? "Silinen Hasta"),
                r.Veteriner!.AdSoyad,
                r.Hizmet!.Ad
            ))
            .FirstOrDefaultAsync();
    }

    // 6. Klinikte sunulan tüm hizmetlerin özet listesi
    public async Task<List<HizmetOzetDto>> TumHizmetleriGetirAsync()
    {
        return await _context.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetOzetDto(h.Id, h.Ad, h.SureDakika, h.Ucret))
            .ToListAsync();
    }

    // 7. Kullanıcının erişebileceği evcil hayvanları listele (IDOR korumalı)
    public async Task<List<EvcilHayvanOzetDto>> KullaniciHayvanlariniGetirAsync(
        string? aktifKullaniciId, bool yetkiliPersonelMi)
    {
        var sorgu = _context.EvcilHayvanlar.AsNoTracking().AsQueryable();

        if (!yetkiliPersonelMi)
        {
            sorgu = sorgu.Where(e => e.SahipId == aktifKullaniciId);
        }

        return await sorgu
            .OrderBy(e => e.Ad)
            .Select(e => new EvcilHayvanOzetDto(e.Id, e.Ad, e.Tur, e.Irk, e.Kilo))
            .ToListAsync();
    }

    // 8. Hayvan adına göre yalnızca kullanıcının yetkili olduğu kaydı bul
    public async Task<HayvanAramaSonucu> HayvanBulAdIleAsync(
        string hayvanAdi, string? aktifKullaniciId, bool yetkiliPersonelMi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return new HayvanAramaSonucu(false, "Lütfen bir evcil hayvan adı belirtin.");
        }

        var aranan = hayvanAdi.Trim();
        var sorgu = _context.EvcilHayvanlar.AsNoTracking().AsQueryable();

        if (!yetkiliPersonelMi)
        {
            sorgu = sorgu.Where(e => e.SahipId == aktifKullaniciId);
        }

        var adaylar = await sorgu
            .Select(e => new { e.Id, e.Ad })
            .ToListAsync();

        var tamEslesme = adaylar
            .Where(e => string.Equals(e.Ad, aranan, StringComparison.CurrentCultureIgnoreCase))
            .ToList();

        if (tamEslesme.Count == 1)
        {
            return new HayvanAramaSonucu(true, null, tamEslesme[0].Id, tamEslesme[0].Ad);
        }

        var kismiEslesme = adaylar
            .Where(e => e.Ad.Contains(aranan, StringComparison.CurrentCultureIgnoreCase))
            .ToList();

        if (kismiEslesme.Count == 1)
        {
            return new HayvanAramaSonucu(true, null, kismiEslesme[0].Id, kismiEslesme[0].Ad);
        }

        if (tamEslesme.Count > 1 || kismiEslesme.Count > 1)
        {
            var eslesenAdlar = string.Join(", ", (tamEslesme.Count > 1 ? tamEslesme : kismiEslesme).Select(e => $"{e.Ad} (ID: {e.Id})"));
            return new HayvanAramaSonucu(false, $"'{aranan}' ile eşleşen birden fazla kayıt bulundu: {eslesenAdlar}.");
        }

        return new HayvanAramaSonucu(false, $"Hesabınıza kayıtlı '{aranan}' adında bir evcil hayvan bulunamadı.");
    }

    // 9. Hayvan adıyla aşı takvimini getir (mevcut AsiTakvimiGetirAsync metodunu yeniden kullanır)
    public async Task<AsiTakvimiSorguSonucu> AsiTakvimiGetirAdIleAsync(
        string hayvanAdi, string? aktifKullaniciId, bool yetkiliPersonelMi)
    {
        var arama = await HayvanBulAdIleAsync(hayvanAdi, aktifKullaniciId, yetkiliPersonelMi);
        if (!arama.Bulundu || !arama.EvcilHayvanId.HasValue)
        {
            return new AsiTakvimiSorguSonucu(Bulundu: false, Yetkili: true, Veri: null, HataMesaji: arama.HataMesaji);
        }

        return await AsiTakvimiGetirAsync(arama.EvcilHayvanId.Value, aktifKullaniciId, yetkiliPersonelMi);
    }

    // 10. Kullanıcının kendi rolüne göre randevularını getir
    public async Task<List<RandevuOzetDto>> KullaniciRandevulariniGetirAsync(
        string? aktifKullaniciId, bool adminMi, bool veterinerMi)
    {
        var sorgu = _context.Randevular.AsNoTracking().AsQueryable();

        if (adminMi)
        {
            // Admin tüm randevuları görür
        }
        else if (veterinerMi)
        {
            sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == aktifKullaniciId);
        }
        else
        {
            sorgu = sorgu.Where(r => r.EvcilHayvan != null
                                     && r.EvcilHayvan.SahipId == aktifKullaniciId
                                     && r.Durum != RandevuDurumu.IptalEdildi);
        }

        return await sorgu
            .OrderByDescending(r => r.RandevuTarihi)
            .Take(20)
            .Select(r => new RandevuOzetDto(
                r.Id,
                r.RandevuTarihi,
                r.SureDakika,
                r.Ucret,
                r.Durum.ToString(),
                r.EvcilHayvan != null ? r.EvcilHayvan.Ad : (r.SilinenHayvanAdi ?? "Silinen Hasta"),
                r.Veteriner!.AdSoyad,
                r.Hizmet!.Ad
            ))
            .ToListAsync();
    }
}