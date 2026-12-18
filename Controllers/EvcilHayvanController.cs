using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Data;
using Vet_Clinic.Models;
using Vet_Clinic.ViewModels;

namespace Vet_Clinic.Controllers;

[Authorize]
public class EvcilHayvanController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;
    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];

    public EvcilHayvanController(AppDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    private string AktifKullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool YetkiliPersonelMi => User.IsInRole("Admin") || User.IsInRole("Veteriner");

    // READ: Admin/Veteriner hepsini, Üye sadece kendi hayvanlarını görür
    public async Task<IActionResult> Index()
    {
        var sorgu = _context.EvcilHayvanlar
            .Include(e => e.AsiKayitlari)
            .Include(e => e.Randevular)
            .AsNoTracking()
            .AsQueryable();

        if (!YetkiliPersonelMi)
        {
            sorgu = sorgu.Where(e => e.SahipId == AktifKullaniciId);
        }

        var hayvanlar = await sorgu.OrderBy(e => e.Ad).ToListAsync();
        return View(hayvanlar);
    }

    // READ (Detay + Aşı Geçmişi)
    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);

        if (hayvan is null)
        {
            return NotFound();
        }

        if (!YetkiliPersonelMi && hayvan.SahipId != AktifKullaniciId)
        {
            return Forbid();
        }

        return View(hayvan);
    }

    // CREATE (GET)
    [HttpGet]
    public IActionResult Ekle()
    {
        return View(new EvcilHayvanFormVM());
    }

    // CREATE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvanFormVM girdi)
    {
        FotografDogrula(girdi.Fotograf);

        if (!ModelState.IsValid)
        {
            return View(girdi);
        }

        var fotografYolu = await FotografKaydetAsync(girdi.Fotograf);

        var yeniHayvan = new EvcilHayvan
        {
            Ad = girdi.Ad.Trim(),
            Tur = girdi.Tur.Trim(),
            Irk = girdi.Irk?.Trim(),
            DogumTarihi = girdi.DogumTarihi,
            Kilo = girdi.Kilo!.Value,
            FotografYolu = fotografYolu,
            SahipId = AktifKullaniciId // Gerçek kullanıcı ID'si
        };

        _context.EvcilHayvanlar.Add(yeniHayvan);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"'{yeniHayvan.Ad}' başarıyla kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE (GET)
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
        if (hayvan is null)
        {
            return NotFound();
        }

        if (!User.IsInRole("Admin") && hayvan.SahipId != AktifKullaniciId)
        {
            return Forbid();
        }

        var vm = new EvcilHayvanFormVM
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotografYolu = hayvan.FotografYolu
        };

        return View(vm);
    }

    // UPDATE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormVM girdi)
    {
        if (id != girdi.Id)
        {
            return BadRequest();
        }

        var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
        if (hayvan is null)
        {
            return NotFound();
        }

        if (!User.IsInRole("Admin") && hayvan.SahipId != AktifKullaniciId)
        {
            return Forbid();
        }

        FotografDogrula(girdi.Fotograf);

        if (!ModelState.IsValid)
        {
            girdi.MevcutFotografYolu = hayvan.FotografYolu;
            return View(girdi);
        }

        if (girdi.Fotograf is not null && girdi.Fotograf.Length > 0)
        {
            EskiFotografiSil(hayvan.FotografYolu);
            hayvan.FotografYolu = await FotografKaydetAsync(girdi.Fotograf);
        }

        hayvan.Ad = girdi.Ad.Trim();
        hayvan.Tur = girdi.Tur.Trim();
        hayvan.Irk = girdi.Irk?.Trim();
        hayvan.DogumTarihi = girdi.DogumTarihi;
        hayvan.Kilo = girdi.Kilo!.Value;

        await _context.SaveChangesAsync();

        TempData["Basari"] = $"'{hayvan.Ad}' bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.Randevular)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (hayvan is null)
        {
            return NotFound();
        }

        if (!User.IsInRole("Admin") && hayvan.SahipId != AktifKullaniciId)
        {
            return Forbid();
        }

        var silinenAd = $"{hayvan.Ad} ({hayvan.Tur})";
        if (silinenAd.Length > 120)
        {
            silinenAd = silinenAd[..120];
        }

        int iptalEdilenSayisi = 0;
        int korunanTamamlananSayisi = 0;

        foreach (var randevu in hayvan.Randevular)
        {
            randevu.SilinenHayvanAdi = silinenAd;
            randevu.EvcilHayvanId = null;

            if (randevu.Durum == RandevuDurumu.Bekliyor || randevu.Durum == RandevuDurumu.Onaylandi)
            {
                randevu.Durum = RandevuDurumu.IptalEdildi;
                iptalEdilenSayisi++;
            }
            else if (randevu.Durum == RandevuDurumu.Tamamlandi)
            {
                korunanTamamlananSayisi++;
            }
        }

        EskiFotografiSil(hayvan.FotografYolu);

        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();

        var mesajParcalari = new List<string> { $"'{hayvan.Ad}' silindi." };
        if (iptalEdilenSayisi > 0)
        {
            mesajParcalari.Add($"{iptalEdilenSayisi} bekleyen/onaylanmış randevusu iptal edildi.");
        }
        if (korunanTamamlananSayisi > 0)
        {
            mesajParcalari.Add($"{korunanTamamlananSayisi} tamamlanmış randevu klinik geçmişinde korundu.");
        }

        TempData["Basari"] = string.Join(" ", mesajParcalari);
        return RedirectToAction(nameof(Index));
    }

    private void FotografDogrula(IFormFile? dosya)
    {
        if (dosya is null || dosya.Length == 0) return;

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
        {
            ModelState.AddModelError(nameof(EvcilHayvanFormVM.Fotograf),
                "Sadece .jpg, .jpeg, .png veya .webp formatında fotoğraf yükleyebilirsiniz.");
        }

        if (dosya.Length > 2 * 1024 * 1024)
        {
            ModelState.AddModelError(nameof(EvcilHayvanFormVM.Fotograf),
                "Fotoğraf boyutu en fazla 2 MB olabilir.");
        }
    }

    private async Task<string?> FotografKaydetAsync(IFormFile? dosya)
    {
        if (dosya is null || dosya.Length == 0) return null;

        var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        var dosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
        var tamYol = Path.Combine(klasor, dosyaAdi);

        await using var akis = new FileStream(tamYol, FileMode.Create);
        await dosya.CopyToAsync(akis);

        return $"/uploads/hayvanlar/{dosyaAdi}";
    }

    private void EskiFotografiSil(string? goreliYol)
    {
        if (string.IsNullOrWhiteSpace(goreliYol)) return;

        var tamYol = Path.Combine(_env.WebRootPath, goreliYol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(tamYol))
        {
            System.IO.File.Delete(tamYol);
        }
    }
}