using Microsoft.AspNetCore.Authorization;   
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Data;
using Vet_Clinic.Models;
using Vet_Clinic.ViewModels;

namespace Vet_Clinic.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerController : Controller
{
    private readonly AppDbContext _context;

    public VeterinerController(AppDbContext context)
    {
        _context = context;
    }

    // READ: Veterinerleri ve verdikleri hizmetleri listele
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var veterinerler = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .AsNoTracking()
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        return View(veterinerler);
    }

    // CREATE (GET)
    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        var vm = new VeterinerFormVM
        {
            TumHizmetler = await HizmetListesiGetirAsync()
        };

        return View(vm);
    }

    // CREATE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerFormVM girdi)
    {
        if (!ModelState.IsValid)
        {
            girdi.TumHizmetler = await HizmetListesiGetirAsync(girdi.SeciliHizmetIdler);
            return View(girdi);
        }

        var seciliHizmetler = await _context.Hizmetler
            .Where(h => girdi.SeciliHizmetIdler.Contains(h.Id))
            .ToListAsync();

        var yeniVeteriner = new Veteriner
        {
            AdSoyad = girdi.AdSoyad.Trim(),
            UzmanlikAlani = girdi.UzmanlikAlani.Trim(),
            MesaiBaslangic = girdi.MesaiBaslangic!.Value,
            MesaiBitis = girdi.MesaiBitis!.Value,
            Hizmetler = seciliHizmetler
        };

        _context.Veterinerler.Add(yeniVeteriner);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"Vet. Hek. '{yeniVeteriner.AdSoyad}' başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE (GET)
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        var seciliIdler = veteriner.Hizmetler.Select(h => h.Id).ToList();

        var vm = new VeterinerFormVM
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            UzmanlikAlani = veteriner.UzmanlikAlani,
            MesaiBaslangic = veteriner.MesaiBaslangic,
            MesaiBitis = veteriner.MesaiBitis,
            SeciliHizmetIdler = seciliIdler,
            TumHizmetler = await HizmetListesiGetirAsync(seciliIdler)
        };

        return View(vm);
    }

    // UPDATE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerFormVM girdi)
    {
        if (id != girdi.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            girdi.TumHizmetler = await HizmetListesiGetirAsync(girdi.SeciliHizmetIdler);
            return View(girdi);
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        veteriner.AdSoyad = girdi.AdSoyad.Trim();
        veteriner.UzmanlikAlani = girdi.UzmanlikAlani.Trim();
        veteriner.MesaiBaslangic = girdi.MesaiBaslangic!.Value;
        veteriner.MesaiBitis = girdi.MesaiBitis!.Value;

        // Çoka-çok hizmet ilişkisini güncelle
        veteriner.Hizmetler.Clear();
        if (girdi.SeciliHizmetIdler.Any())
        {
            var seciliHizmetler = await _context.Hizmetler
                .Where(h => girdi.SeciliHizmetIdler.Contains(h.Id))
                .ToListAsync();

            foreach (var hizmet in seciliHizmetler)
            {
                veteriner.Hizmetler.Add(hizmet);
            }
        }

        await _context.SaveChangesAsync();

        TempData["Basari"] = $"Vet. Hek. '{veteriner.AdSoyad}' güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await _context.Veterinerler
            .Include(v => v.Randevular)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        if (veteriner.Randevular.Any())
        {
            TempData["Hata"] = $"'{veteriner.AdSoyad}' adına kayıtlı randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.Veterinerler.Remove(veteriner);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"Vet. Hek. '{veteriner.AdSoyad}' silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> HizmetListesiGetirAsync(List<int>? seciliIdler = null)
    {
        var seciliSet = seciliIdler is not null ? seciliIdler.ToHashSet() : new HashSet<int>();

        return await _context.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new SelectListItem
            {
                Value = h.Id.ToString(),
                Text = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:N2} ₺)",
                Selected = seciliSet.Contains(h.Id)
            })
            .ToListAsync();
    }
}