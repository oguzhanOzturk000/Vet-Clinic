using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Data;
using Vet_Clinic.Models;
using Vet_Clinic.ViewModels;

namespace Vet_Clinic.Controllers;

[Authorize]
public class AsiKaydiController : Controller
{
    private readonly AppDbContext _context;

    public AsiKaydiController(AppDbContext context)
    {
        _context = context;
    }

    private string AktifKullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool YetkiliPersonelMi => User.IsInRole("Admin") || User.IsInRole("Veteriner");

    public async Task<IActionResult> Index(int? evcilHayvanId)
    {
        var sorgu = _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .AsNoTracking()
            .AsQueryable();

        if (!YetkiliPersonelMi)
        {
            sorgu = sorgu.Where(a => a.EvcilHayvan!.SahipId == AktifKullaniciId);
        }

        if (evcilHayvanId.HasValue)
        {
            sorgu = sorgu.Where(a => a.EvcilHayvanId == evcilHayvanId.Value);
        }

        var kayitlar = await sorgu
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();

        return View(kayitlar);
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Ekle(int? evcilHayvanId)
    {
        if (evcilHayvanId.HasValue && !YetkiliPersonelMi)
        {
            var sahipMi = await _context.EvcilHayvanlar
                .AnyAsync(e => e.Id == evcilHayvanId.Value && e.SahipId == AktifKullaniciId);
            if (!sahipMi) return Forbid();
        }

        var vm = new AsiKaydiFormVM
        {
            EvcilHayvanId = evcilHayvanId,
            EvcilHayvanlar = await EvcilHayvanListesiGetirAsync(evcilHayvanId)
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Ekle(AsiKaydiFormVM girdi)
    {
        if (!ModelState.IsValid)
        {
            girdi.EvcilHayvanlar = await EvcilHayvanListesiGetirAsync(girdi.EvcilHayvanId);
            return View(girdi);
        }

        if (!YetkiliPersonelMi)
        {
            var sahipMi = await _context.EvcilHayvanlar
                .AnyAsync(e => e.Id == girdi.EvcilHayvanId!.Value && e.SahipId == AktifKullaniciId);
            if (!sahipMi) return Forbid();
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

    [HttpGet]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (kayit is null) return NotFound();

        if (!YetkiliPersonelMi && kayit.EvcilHayvan?.SahipId != AktifKullaniciId)
        {
            return Forbid();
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Duzenle(int id, AsiKaydiFormVM girdi)
    {
        if (id != girdi.Id) return BadRequest();

        var kayit = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (kayit is null) return NotFound();

        if (!YetkiliPersonelMi && kayit.EvcilHayvan?.SahipId != AktifKullaniciId)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            girdi.EvcilHayvanlar = await EvcilHayvanListesiGetirAsync(girdi.EvcilHayvanId);
            return View(girdi);
        }

        if (!YetkiliPersonelMi)
        {
            var sahipMi = await _context.EvcilHayvanlar
                .AnyAsync(e => e.Id == girdi.EvcilHayvanId!.Value && e.SahipId == AktifKullaniciId);
            if (!sahipMi) return Forbid();
        }

        kayit.EvcilHayvanId = girdi.EvcilHayvanId!.Value;
        kayit.AsiAdi = girdi.AsiAdi.Trim();
        kayit.YapildigiTarih = girdi.YapildigiTarih!.Value;
        kayit.SonrakiDozTarihi = girdi.SonrakiDozTarihi;

        await _context.SaveChangesAsync();

        TempData["Basari"] = $"'{kayit.AsiAdi}' aşı kaydı güncellendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (kayit is null) return NotFound();

        if (!YetkiliPersonelMi && kayit.EvcilHayvan?.SahipId != AktifKullaniciId)
        {
            return Forbid();
        }

        var hayvanId = kayit.EvcilHayvanId;
        _context.AsiKayitlari.Remove(kayit);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"'{kayit.AsiAdi}' aşı kaydı silindi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvanId });
    }

    private async Task<List<SelectListItem>> EvcilHayvanListesiGetirAsync(int? seciliId = null)
    {
        var sorgu = _context.EvcilHayvanlar.AsNoTracking().AsQueryable();

        if (!YetkiliPersonelMi)
        {
            sorgu = sorgu.Where(e => e.SahipId == AktifKullaniciId);
        }

        return await sorgu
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