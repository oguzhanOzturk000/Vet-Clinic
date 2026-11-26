using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Data;
using Vet_Clinic.Models;
using Vet_Clinic.ViewModels;

namespace Vet_Clinic.Controllers;

public class AsiKaydiController : Controller
{
    private readonly AppDbContext _context;

    public AsiKaydiController(AppDbContext context)
    {
        _context = context;
    }

    // READ: Tüm aşı kayıtlarını listele (isteğe bağlı hayvana göre filtrele)
    public async Task<IActionResult> Index(int? evcilHayvanId)
    {
        var sorgu = _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .AsNoTracking()
            .AsQueryable();

        if (evcilHayvanId.HasValue)
        {
            sorgu = sorgu.Where(a => a.EvcilHayvanId == evcilHayvanId.Value);
        }

        var kayitlar = await sorgu
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();

        return View(kayitlar);
    }

    // CREATE (GET)
    [HttpGet]
    public async Task<IActionResult> Ekle(int? evcilHayvanId)
    {
        var vm = new AsiKaydiFormVM
        {
            EvcilHayvanId = evcilHayvanId,
            EvcilHayvanlar = await EvcilHayvanListesiGetirAsync(evcilHayvanId)
        };

        return View(vm);
    }

    // CREATE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiKaydiFormVM girdi)
    {
        if (!ModelState.IsValid)
        {
            girdi.EvcilHayvanlar = await EvcilHayvanListesiGetirAsync(girdi.EvcilHayvanId);
            return View(girdi);
        }

        var yeniKayit = new AsiKaydi
        {
            EvcilHayvanId = girdi.EvcilHayvanId!.Value,
            AsiAdi = girdi.AsiAdi.Trim(),
            YapildigiTarih = girdi.YapildigiTarih!.Value,
            SonrakiDozTarihi = girdi.SonrakiDozTarihi
        };

        _context.AsiKayitlari.Add(yeniKayit);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"'{yeniKayit.AsiAdi}' aşı kaydı eklendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = yeniKayit.EvcilHayvanId });
    }

    // UPDATE (GET)
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await _context.AsiKayitlari.FindAsync(id);
        if (kayit is null)
        {
            return NotFound();
        }

        var vm = new AsiKaydiFormVM
        {
            Id = kayit.Id,
            EvcilHayvanId = kayit.EvcilHayvanId,
            AsiAdi = kayit.AsiAdi,
            YapildigiTarih = kayit.YapildigiTarih,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi,
            EvcilHayvanlar = await EvcilHayvanListesiGetirAsync(kayit.EvcilHayvanId)
        };

        return View(vm);
    }

    // UPDATE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKaydiFormVM girdi)
    {
        if (id != girdi.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            girdi.EvcilHayvanlar = await EvcilHayvanListesiGetirAsync(girdi.EvcilHayvanId);
            return View(girdi);
        }

        var kayit = await _context.AsiKayitlari.FindAsync(id);
        if (kayit is null)
        {
            return NotFound();
        }

        kayit.EvcilHayvanId = girdi.EvcilHayvanId!.Value;
        kayit.AsiAdi = girdi.AsiAdi.Trim();
        kayit.YapildigiTarih = girdi.YapildigiTarih!.Value;
        kayit.SonrakiDozTarihi = girdi.SonrakiDozTarihi;

        await _context.SaveChangesAsync();

        TempData["Basari"] = $"'{kayit.AsiAdi}' aşı kaydı güncellendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }

    // DELETE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await _context.AsiKayitlari.FindAsync(id);
        if (kayit is null)
        {
            return NotFound();
        }

        var hayvanId = kayit.EvcilHayvanId;
        _context.AsiKayitlari.Remove(kayit);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"'{kayit.AsiAdi}' aşı kaydı silindi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvanId });
    }

    private async Task<List<SelectListItem>> EvcilHayvanListesiGetirAsync(int? seciliId = null)
    {
        return await _context.EvcilHayvanlar
            .AsNoTracking()
            .OrderBy(e => e.Ad)
            .Select(e => new SelectListItem
            {
                Value = e.Id.ToString(),
                Text = $"{e.Ad} ({e.Tur})",
                Selected = seciliId.HasValue && e.Id == seciliId.Value
            })
            .ToListAsync();
    }
}   