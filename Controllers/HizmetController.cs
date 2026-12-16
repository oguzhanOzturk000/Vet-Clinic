using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Data;
using Vet_Clinic.Models;
using Vet_Clinic.ViewModels;

namespace Vet_Clinic.Controllers;

[Authorize(Roles = "Admin")]
public class HizmetController : Controller
{
    private readonly AppDbContext _context;

    public HizmetController(AppDbContext context)
    {
        _context = context;
    }

    // READ: Tüm hizmetleri listele
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var hizmetler = await _context.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .ToListAsync();

        return View(hizmetler);
    }

    // CREATE (GET)
    [HttpGet]
    public IActionResult Ekle()
    {
        return View(new HizmetFormVM());
    }

    // CREATE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(HizmetFormVM girdi)
    {
        // İş kuralı: Aynı isimde hizmet zaten var mı?
        if (!string.IsNullOrWhiteSpace(girdi.Ad))
        {
            var arananAd = girdi.Ad.Trim().ToLower();
            bool ayniAdVarMi = await _context.Hizmetler
                .AnyAsync(h => h.Ad.ToLower() == arananAd);

            if (ayniAdVarMi)
            {
                ModelState.AddModelError(nameof(girdi.Ad), "Bu isimde bir hizmet zaten kayıtlı.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(girdi);
        }

        var yeniHizmet = new Hizmet
        {
            Ad = girdi.Ad.Trim(),
            Aciklama = girdi.Aciklama?.Trim(),
            SureDakika = girdi.SureDakika!.Value,
            Ucret = girdi.Ucret!.Value
        };

        _context.Hizmetler.Add(yeniHizmet);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"'{yeniHizmet.Ad}' hizmeti başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE (GET)
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet is null)
        {
            return NotFound();
        }

        var vm = new HizmetFormVM
        {
            Id = hizmet.Id,
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret
        };

        return View(vm);
    }

    // UPDATE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HizmetFormVM girdi)
    {
        if (id != girdi.Id)
        {
            return BadRequest();
        }

        if (!string.IsNullOrWhiteSpace(girdi.Ad))
        {
            var arananAd = girdi.Ad.Trim().ToLower();
            bool ayniAdVarMi = await _context.Hizmetler
                .AnyAsync(h => h.Id != id && h.Ad.ToLower() == arananAd);

            if (ayniAdVarMi)
            {
                ModelState.AddModelError(nameof(girdi.Ad), "Bu isimde başka bir hizmet zaten kayıtlı.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(girdi);
        }

        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet is null)
        {
            return NotFound();
        }

        hizmet.Ad = girdi.Ad.Trim();
        hizmet.Aciklama = girdi.Aciklama?.Trim();
        hizmet.SureDakika = girdi.SureDakika!.Value;
        hizmet.Ucret = girdi.Ucret!.Value;

        await _context.SaveChangesAsync();

        TempData["Basari"] = $"'{hizmet.Ad}' hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await _context.Hizmetler
            .Include(h => h.Randevular)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet is null)
        {
            return NotFound();
        }

        if (hizmet.Randevular.Any())
        {
            TempData["Hata"] = $"'{hizmet.Ad}' hizmetine bağlı randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Hizmetler.Remove(hizmet);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"'{hizmet.Ad}' hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }
}