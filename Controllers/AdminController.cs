using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Data;
using Vet_Clinic.Models;
using Vet_Clinic.Services;
using Vet_Clinic.ViewModels;

namespace Vet_Clinic.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<UygulamaKullanicisi> _userManager;
    private readonly IKlinikRaporServisi _raporServisi;
    private readonly IKlinikAyarServisi _klinikAyarServisi;

    public AdminController(
        AppDbContext context,
        UserManager<UygulamaKullanicisi> userManager,
        IKlinikRaporServisi raporServisi,
        IKlinikAyarServisi klinikAyarServisi)
    {
        _context = context;
        _userManager = userManager;
        _raporServisi = raporServisi;
        _klinikAyarServisi = klinikAyarServisi;
    }

    public async Task<IActionResult> Index()
    {
        var uyeler = await _userManager.GetUsersInRoleAsync("Uye");
        var hizmetCiroRaporu = await _raporServisi.HizmetCiroRaporuGetirAsync();

        var bekleyenHam = await _context.Randevular
            .AsNoTracking()
            .Where(r => r.Durum == RandevuDurumu.Bekliyor)
            .OrderBy(r => r.RandevuTarihi)
            .Take(10)
            .Select(r => new
            {
                r.Id,
                r.RandevuTarihi,
                EvcilHayvanAdi = r.EvcilHayvan != null ? r.EvcilHayvan.Ad : (r.SilinenHayvanAdi ?? "Silinen Hasta"),
                SahipId = r.EvcilHayvan != null ? r.EvcilHayvan.SahipId : null,
                VeterinerAdi = r.Veteriner!.AdSoyad,
                HizmetAdi = r.Hizmet!.Ad,
                r.Ucret
            })
            .ToListAsync();

        var sahipIdleri = bekleyenHam
            .Select(x => x.SahipId)
            .Where(id => !string.IsNullOrEmpty(id))
            .Distinct()
            .ToList();

        var sahipAdlari = await _context.Users
            .AsNoTracking()
            .Where(u => sahipIdleri.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.AdSoyad);

        var bekleyenRandevular = bekleyenHam
            .Select(x => new BekleyenRandevuSatiri(
                x.Id,
                x.RandevuTarihi,
                x.EvcilHayvanAdi,
                !string.IsNullOrEmpty(x.SahipId) && sahipAdlari.TryGetValue(x.SahipId, out var ad) ? ad : "Belirtilmedi",
                x.VeterinerAdi,
                x.HizmetAdi,
                x.Ucret
            ))
            .ToList();

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var otuzGunSonra = bugun.AddDays(30);

        var yaklasanAsilar = await _context.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.SonrakiDozTarihi.HasValue
                        && a.SonrakiDozTarihi.Value >= bugun
                        && a.SonrakiDozTarihi.Value <= otuzGunSonra)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Take(8)
            .Select(a => new YaklasanAsiSatiri(
                a.Id,
                a.EvcilHayvan!.Ad,
                a.AsiAdi,
                a.SonrakiDozTarihi!.Value
            ))
            .ToListAsync();

        var model = new AdminPanelViewModel
        {
            KlinikAyarlari = _klinikAyarServisi.Getir(),
            ToplamUyeSayisi = uyeler.Count,
            ToplamVeterinerSayisi = await _context.Veterinerler.CountAsync(),
            ToplamEvcilHayvanSayisi = await _context.EvcilHayvanlar.CountAsync(),
            ToplamHizmetSayisi = await _context.Hizmetler.CountAsync(),
            BekleyenRandevuSayisi = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            OnayliRandevuSayisi = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Onaylandi),
            TamamlananRandevuSayisi = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Tamamlandi),
            ToplamCiro = hizmetCiroRaporu.Sum(x => x.ToplamCiro),
            HizmetCiroRaporu = hizmetCiroRaporu,
            BekleyenRandevular = bekleyenRandevular,
            YaklasanAsilar = yaklasanAsilar
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HizliDurumGuncelle(int id, RandevuDurumu yeniDurum)
    {
        if (yeniDurum != RandevuDurumu.Onaylandi && yeniDurum != RandevuDurumu.Reddedildi)
        {
            TempData["Hata"] = "Geçersiz durum işlemi.";
            return RedirectToAction(nameof(Index));
        }

        var randevu = await _context.Randevular.FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
        {
            TempData["Hata"] = "Randevu bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor || randevu.EvcilHayvanId is null)
        {
            TempData["Hata"] = "Bu randevu artık onay bekleyen durumda değil (iptal edilmiş veya güncellenmiş olabilir).";
            return RedirectToAction(nameof(Index));
        }

        randevu.Durum = yeniDurum;
        await _context.SaveChangesAsync();

        TempData["Basari"] = yeniDurum == RandevuDurumu.Onaylandi
            ? $"#{id} numaralı randevu onaylandı."
            : $"#{id} numaralı randevu reddedildi.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KlinikAyarGuncelle(
        string klinikAdi,
        List<DayOfWeek>? acikGunler,
        TimeOnly acilisSaati,
        TimeOnly kapanisSaati)
    {
        if (string.IsNullOrWhiteSpace(klinikAdi))
        {
            TempData["Hata"] = "Klinik adı boş bırakılamaz.";
            return RedirectToAction(nameof(Index));
        }

        var gecerliGunler = acikGunler?
            .Where(g => Enum.IsDefined(typeof(DayOfWeek), g))
            .Distinct()
            .ToList() ?? [];

        if (gecerliGunler.Count == 0)
        {
            TempData["Hata"] = "En az bir çalışma günü seçmelisiniz.";
            return RedirectToAction(nameof(Index));
        }

        if (kapanisSaati <= acilisSaati)
        {
            TempData["Hata"] = "Klinik kapanış saati, açılış saatinden sonra olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        var yeniAyarlar = new KlinikAyarlari
        {
            KlinikAdi = klinikAdi.Trim(),
            AcikGunler = KlinikAyarlari.HaftaSirasi.Where(gecerliGunler.Contains).ToList(),
            AcilisSaati = acilisSaati,
            KapanisSaati = kapanisSaati
        };

        await _klinikAyarServisi.GuncelleAsync(yeniAyarlar);

        TempData["Basari"] = $"Klinik çalışma saatleri güncellendi ({yeniAyarlar.CalismaGunleri} · {acilisSaati:HH:mm} - {kapanisSaati:HH:mm}).";
        return RedirectToAction(nameof(Index));
    }
}