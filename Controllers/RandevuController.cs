using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Data;
using Vet_Clinic.Models;
using Vet_Clinic.Services;
using Vet_Clinic.ViewModels;

namespace Vet_Clinic.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private readonly AppDbContext _context;
    private readonly IRandevuServisi _randevuServisi;

    public RandevuController(AppDbContext context, IRandevuServisi randevuServisi)
    {
        _context = context;
        _randevuServisi = randevuServisi;
    }

    private string AktifKullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // READ: Role göre filtrelenmiş randevu listesi
    public async Task<IActionResult> Index()
    {
        var sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsNoTracking()
            .AsQueryable();

        if (User.IsInRole("Admin"))
        {
            // Admin tüm randevuları görür
        }
        else if (User.IsInRole("Veteriner"))
        {
            sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == AktifKullaniciId);
        }
        else
        {
            sorgu = sorgu.Where(r => r.EvcilHayvan != null
                                     && r.EvcilHayvan.SahipId == AktifKullaniciId
                                     && r.Durum != RandevuDurumu.IptalEdildi);
        }

        var randevular = await sorgu
            .OrderByDescending(r => r.RandevuTarihi)
            .ToListAsync();

        // Veteriner rolü için 1 aylık takvim verisi (yalnızca kendi yaklaşan randevuları ve bu hastaların yaklaşan aşıları)
        if (User.IsInRole("Veteriner") && !User.IsInRole("Admin"))
        {
            var bugunTarih = DateTime.Today;
            var bugunDateOnly = DateOnly.FromDateTime(bugunTarih);

            var kendiHayvanIdleri = randevular
                .Where(r => r.EvcilHayvanId.HasValue
                            && r.Durum != RandevuDurumu.Reddedildi
                            && r.Durum != RandevuDurumu.IptalEdildi)
                .Select(r => r.EvcilHayvanId!.Value)
                .Distinct()
                .ToList();

            var yaklasanAsilar = kendiHayvanIdleri.Count > 0
                ? await _context.AsiKayitlari
                    .AsNoTracking()
                    .Where(a => a.SonrakiDozTarihi.HasValue
                                && a.SonrakiDozTarihi.Value >= bugunDateOnly
                                && kendiHayvanIdleri.Contains(a.EvcilHayvanId))
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .Select(a => new
                    {
                        id = a.Id,
                        tip = "asi",
                        tarih = a.SonrakiDozTarihi!.Value.ToString("yyyy-MM-dd"),
                        saat = "",
                        baslik = a.AsiAdi,
                        altBaslik = a.EvcilHayvan!.Ad,
                        durum = "Asi",
                        hayvanId = a.EvcilHayvanId
                    })
                    .ToListAsync()
                : [];

            var yaklasanRandevular = randevular
                .Where(r => r.RandevuTarihi.Date >= bugunTarih
                            && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
                .OrderBy(r => r.RandevuTarihi)
                .Select(r => new
                {
                    id = r.Id,
                    tip = "randevu",
                    tarih = r.RandevuTarihi.ToString("yyyy-MM-dd"),
                    saat = r.RandevuTarihi.ToString("HH:mm"),
                    baslik = r.EvcilHayvan?.Ad ?? r.SilinenHayvanAdi ?? "Hasta",
                    altBaslik = r.Hizmet?.Ad ?? "Hizmet",
                    durum = r.Durum.ToString(),
                    hayvanId = r.EvcilHayvanId ?? 0
                })
                .ToList();

            var tumEtkinlikler = yaklasanRandevular.Cast<object>().Concat(yaklasanAsilar).ToList();
            ViewBag.VeterinerTakvimJson = JsonSerializer.Serialize(tumEtkinlikler);
            ViewBag.YaklasanRandevuSayisi = yaklasanRandevular.Count;
            ViewBag.YaklasanAsiSayisi = yaklasanAsilar.Count;
        }

        return View(randevular);
    }

    // CREATE (GET)
    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        var vm = new RandevuFormVM();
        await ListeleriDoldurAsync(vm);
        return View(vm);
    }

    // CREATE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(RandevuFormVM girdi)
    {
        if (!ModelState.IsValid)
        {
            await ListeleriDoldurAsync(girdi);
            return View(girdi);
        }

        if (!User.IsInRole("Admin"))
        {
            var sahipMi = await _context.EvcilHayvanlar
                .AnyAsync(e => e.Id == girdi.EvcilHayvanId!.Value && e.SahipId == AktifKullaniciId);
            if (!sahipMi) return Forbid();
        }

        var sonuc = await _randevuServisi.OlusturAsync(
            girdi.EvcilHayvanId!.Value,
            girdi.VeterinerId!.Value,
            girdi.HizmetId!.Value,
            girdi.RandevuTarihi!.Value);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await ListeleriDoldurAsync(girdi);
            return View(girdi);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    // UPDATE (GET)
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu is null) return NotFound();

        if (!User.IsInRole("Admin") && (randevu.EvcilHayvan?.SahipId != AktifKullaniciId || randevu.Durum != RandevuDurumu.Bekliyor))
        {
            return Forbid();
        }

        if (randevu.EvcilHayvanId is null)
        {
            TempData["Hata"] = "Evcil hayvanı silinmiş bir randevu düzenlenemez.";
            return RedirectToAction(nameof(Index));
        }

        var vm = new RandevuFormVM
        {
            Id = randevu.Id,
            EvcilHayvanId = randevu.EvcilHayvanId,
            VeterinerId = randevu.VeterinerId,
            HizmetId = randevu.HizmetId,
            RandevuTarihi = randevu.RandevuTarihi
        };

        await ListeleriDoldurAsync(vm);
        return View(vm);
    }

    // UPDATE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, RandevuFormVM girdi)
    {
        if (id != girdi.Id) return BadRequest();

        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu is null) return NotFound();

        if (!User.IsInRole("Admin") && (randevu.EvcilHayvan?.SahipId != AktifKullaniciId || randevu.Durum != RandevuDurumu.Bekliyor))
        {
            return Forbid();
        }

        if (randevu.EvcilHayvanId is null)
        {
            TempData["Hata"] = "Evcil hayvanı silinmiş bir randevu düzenlenemez.";
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            await ListeleriDoldurAsync(girdi);
            return View(girdi);
        }

        if (!User.IsInRole("Admin"))
        {
            var sahipMi = await _context.EvcilHayvanlar
                .AnyAsync(e => e.Id == girdi.EvcilHayvanId!.Value && e.SahipId == AktifKullaniciId);
            if (!sahipMi) return Forbid();
        }

        var sonuc = await _randevuServisi.GuncelleAsync(
            id,
            girdi.EvcilHayvanId!.Value,
            girdi.VeterinerId!.Value,
            girdi.HizmetId!.Value,
            girdi.RandevuTarihi!.Value);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await ListeleriDoldurAsync(girdi);
            return View(girdi);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    // ONAYLA / REDDET / MUAYENE NOTU (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> DurumGuncelle(int id, RandevuDurumu yeniDurum, string? muayeneNotu)
    {
        if (!User.IsInRole("Admin"))
        {
            var kendiRandevusuMu = await _context.Randevular
                .AnyAsync(r => r.Id == id && r.Veteriner!.KullaniciId == AktifKullaniciId);
            if (!kendiRandevusuMu) return Forbid();
        }

        var sonuc = await _randevuServisi.DurumGuncelleAsync(id, yeniDurum, muayeneNotu);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    // DELETE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu is null) return NotFound();

        if (!User.IsInRole("Admin") && (randevu.EvcilHayvan?.SahipId != AktifKullaniciId || randevu.Durum != RandevuDurumu.Bekliyor))
        {
            return Forbid();
        }

        var sonuc = await _randevuServisi.SilAsync(id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    private async Task ListeleriDoldurAsync(RandevuFormVM vm)
    {
        var hayvanSorgu = _context.EvcilHayvanlar.AsNoTracking().AsQueryable();
        if (!User.IsInRole("Admin"))
        {
            hayvanSorgu = hayvanSorgu.Where(e => e.SahipId == AktifKullaniciId);
        }

        vm.EvcilHayvanlar = await hayvanSorgu
            .OrderBy(e => e.Ad)
            .Select(e => new SelectListItem
            {
                Value = e.Id.ToString(),
                Text = $"{e.Ad} ({e.Tur})",
                Selected = vm.EvcilHayvanId == e.Id
            })
            .ToListAsync();

        vm.Hizmetler = await _context.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new SelectListItem
            {
                Value = h.Id.ToString(),
                Text = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:N2} ₺)",
                Selected = vm.HizmetId == h.Id
            })
            .ToListAsync();

        vm.Veterinerler = await _context.Veterinerler
            .AsNoTracking()
            .OrderBy(v => v.AdSoyad)
            .Select(v => new SelectListItem
            {
                Value = v.Id.ToString(),
                Text = $"{v.AdSoyad} ({v.MesaiBaslangic:HH:mm}-{v.MesaiBitis:HH:mm})",
                Selected = vm.VeterinerId == v.Id
            })
            .ToListAsync();
    }
}