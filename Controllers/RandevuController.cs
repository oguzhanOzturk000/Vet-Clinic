using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Data;
using Vet_Clinic.Models;
using Vet_Clinic.Services;
using Vet_Clinic.ViewModels;

namespace Vet_Clinic.Controllers;

public class RandevuController : Controller
{
    private readonly AppDbContext _context;
    private readonly IRandevuServisi _randevuServisi;

    public RandevuController(AppDbContext context, IRandevuServisi randevuServisi)
    {
        _context = context;
        _randevuServisi = randevuServisi;
    }

    // READ: Tüm randevuları listele
    public async Task<IActionResult> Index()
    {
        var randevular = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsNoTracking()
            .OrderByDescending(r => r.RandevuTarihi)
            .ToListAsync();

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
        var randevu = await _context.Randevular.FindAsync(id);
        if (randevu is null)
        {
            return NotFound();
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
        if (id != girdi.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await ListeleriDoldurAsync(girdi);
            return View(girdi);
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
    public async Task<IActionResult> DurumGuncelle(int id, RandevuDurumu yeniDurum, string? muayeneNotu)
    {
        var sonuc = await _randevuServisi.DurumGuncelleAsync(id, yeniDurum, muayeneNotu);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    // DELETE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _randevuServisi.SilAsync(id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    private async Task ListeleriDoldurAsync(RandevuFormVM vm)
    {
        vm.EvcilHayvanlar = await _context.EvcilHayvanlar
            .AsNoTracking()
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