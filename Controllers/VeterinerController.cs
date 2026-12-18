using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Data;
using Vet_Clinic.Models;
using Vet_Clinic.Services;
using Vet_Clinic.ViewModels;

namespace Vet_Clinic.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerController : Controller
{
    private readonly AppDbContext _context;
    private readonly IKlinikAyarServisi _klinikAyarServisi;
    private readonly UserManager<UygulamaKullanicisi> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public VeterinerController(
        AppDbContext context,
        IKlinikAyarServisi klinikAyarServisi,
        UserManager<UygulamaKullanicisi> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _context = context;
        _klinikAyarServisi = klinikAyarServisi;
        _userManager = userManager;
        _roleManager = roleManager;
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

        if (User.IsInRole("Admin"))
        {
            var kullaniciIdler = veterinerler
                .Select(v => v.KullaniciId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();

            ViewBag.BagliEpostalar = await _context.Users
                .AsNoTracking()
                .Where(u => kullaniciIdler.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.Email ?? u.UserName ?? string.Empty);
        }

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
        KlinikSaatleriDogrula(girdi);

        if (!ModelState.IsValid)
        {
            girdi.TumHizmetler = await HizmetListesiGetirAsync(girdi.SeciliHizmetIdler);
            return View(girdi);
        }

        string? olusturulanKullaniciId = null;
        if (!string.IsNullOrWhiteSpace(girdi.GirisEposta) && !string.IsNullOrWhiteSpace(girdi.GirisParola))
        {
            var hesapSonuc = await VeterinerHesabiOlusturAsync(girdi.AdSoyad.Trim(), girdi.GirisEposta.Trim(), girdi.GirisParola);
            if (!hesapSonuc.Basarili)
            {
                ModelState.AddModelError(nameof(girdi.GirisEposta), hesapSonuc.HataMesaji!);
                girdi.TumHizmetler = await HizmetListesiGetirAsync(girdi.SeciliHizmetIdler);
                return View(girdi);
            }

            olusturulanKullaniciId = hesapSonuc.KullaniciId;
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
            KullaniciId = olusturulanKullaniciId,
            Hizmetler = seciliHizmetler
        };

        _context.Veterinerler.Add(yeniVeteriner);
        await _context.SaveChangesAsync();

        TempData["Basari"] = olusturulanKullaniciId is not null
            ? $"Vet. Hek. '{yeniVeteriner.AdSoyad}' ve giriş hesabı ({girdi.GirisEposta!.Trim()}) başarıyla oluşturuldu."
            : $"Vet. Hek. '{yeniVeteriner.AdSoyad}' başarıyla eklendi.";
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
        string? bagliEposta = null;
        if (!string.IsNullOrWhiteSpace(veteriner.KullaniciId))
        {
            var bagliKullanici = await _userManager.FindByIdAsync(veteriner.KullaniciId);
            bagliEposta = bagliKullanici?.Email;
        }

        var vm = new VeterinerFormVM
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            UzmanlikAlani = veteriner.UzmanlikAlani,
            MesaiBaslangic = veteriner.MesaiBaslangic,
            MesaiBitis = veteriner.MesaiBitis,
            SeciliHizmetIdler = seciliIdler,
            TumHizmetler = await HizmetListesiGetirAsync(seciliIdler),
            BagliHesapEposta = bagliEposta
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

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return NotFound();
        }

        string? mevcutBagliEposta = null;
        UygulamaKullanicisi? bagliKullanici = null;
        if (!string.IsNullOrWhiteSpace(veteriner.KullaniciId))
        {
            bagliKullanici = await _userManager.FindByIdAsync(veteriner.KullaniciId);
            mevcutBagliEposta = bagliKullanici?.Email;
        }

        KlinikSaatleriDogrula(girdi);

        if (!ModelState.IsValid)
        {
            girdi.BagliHesapEposta = mevcutBagliEposta;
            girdi.TumHizmetler = await HizmetListesiGetirAsync(girdi.SeciliHizmetIdler);
            return View(girdi);
        }

        bool yeniHesapEklendi = false;
        if (string.IsNullOrWhiteSpace(veteriner.KullaniciId)
            && !string.IsNullOrWhiteSpace(girdi.GirisEposta)
            && !string.IsNullOrWhiteSpace(girdi.GirisParola))
        {
            var hesapSonuc = await VeterinerHesabiOlusturAsync(girdi.AdSoyad.Trim(), girdi.GirisEposta.Trim(), girdi.GirisParola);
            if (!hesapSonuc.Basarili)
            {
                ModelState.AddModelError(nameof(girdi.GirisEposta), hesapSonuc.HataMesaji!);
                girdi.TumHizmetler = await HizmetListesiGetirAsync(girdi.SeciliHizmetIdler);
                return View(girdi);
            }

            veteriner.KullaniciId = hesapSonuc.KullaniciId;
            yeniHesapEklendi = true;
        }

        veteriner.AdSoyad = girdi.AdSoyad.Trim();
        veteriner.UzmanlikAlani = girdi.UzmanlikAlani.Trim();
        veteriner.MesaiBaslangic = girdi.MesaiBaslangic!.Value;
        veteriner.MesaiBitis = girdi.MesaiBitis!.Value;

        if (bagliKullanici is not null && bagliKullanici.AdSoyad != veteriner.AdSoyad)
        {
            bagliKullanici.AdSoyad = veteriner.AdSoyad;
            await _userManager.UpdateAsync(bagliKullanici);
        }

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

        TempData["Basari"] = yeniHesapEklendi
            ? $"Vet. Hek. '{veteriner.AdSoyad}' güncellendi ve giriş hesabı ({girdi.GirisEposta!.Trim()}) bağlandı."
            : $"Vet. Hek. '{veteriner.AdSoyad}' güncellendi.";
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

        var bagliKullaniciId = veteriner.KullaniciId;
        var veterinerAdi = veteriner.AdSoyad;

        _context.Veterinerler.Remove(veteriner);
        await _context.SaveChangesAsync();

        bool hesapSilindi = false;
        if (!string.IsNullOrWhiteSpace(bagliKullaniciId))
        {
            var bagliKullanici = await _userManager.FindByIdAsync(bagliKullaniciId);
            if (bagliKullanici is not null && !await _userManager.IsInRoleAsync(bagliKullanici, "Admin"))
            {
                var baskaHayvaniVarMi = await _context.EvcilHayvanlar
                    .AnyAsync(e => e.SahipId == bagliKullaniciId);

                if (baskaHayvaniVarMi)
                {
                    await _userManager.RemoveFromRoleAsync(bagliKullanici, "Veteriner");
                }
                else
                {
                    var silmeSonuc = await _userManager.DeleteAsync(bagliKullanici);
                    hesapSilindi = silmeSonuc.Succeeded;
                }
            }
        }

        TempData["Basari"] = hesapSilindi
            ? $"Vet. Hek. '{veterinerAdi}' ve bağlı giriş hesabı silindi."
            : $"Vet. Hek. '{veterinerAdi}' silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<(bool Basarili, string? KullaniciId, string? HataMesaji)> VeterinerHesabiOlusturAsync(
        string adSoyad, string eposta, string parola)
    {
        var mevcut = await _userManager.FindByEmailAsync(eposta);
        if (mevcut is not null)
        {
            return (false, null, "Bu e-posta adresi zaten başka bir hesap tarafından kullanılıyor.");
        }

        if (!await _roleManager.RoleExistsAsync("Veteriner"))
        {
            await _roleManager.CreateAsync(new IdentityRole("Veteriner"));
        }

        var yeniKullanici = new UygulamaKullanicisi
        {
            UserName = eposta,
            Email = eposta,
            AdSoyad = adSoyad,
            EmailConfirmed = true
        };

        var sonuc = await _userManager.CreateAsync(yeniKullanici, parola);
        if (!sonuc.Succeeded)
        {
            var hata = string.Join(" ", sonuc.Errors.Select(e => e.Description));
            return (false, null, string.IsNullOrWhiteSpace(hata) ? "Veteriner hesabı oluşturulamadı." : hata);
        }

        await _userManager.AddToRoleAsync(yeniKullanici, "Veteriner");
        return (true, yeniKullanici.Id, null);
    }

    private void KlinikSaatleriDogrula(VeterinerFormVM girdi)
    {
        var klinik = _klinikAyarServisi.Getir();
        if (girdi.MesaiBaslangic.HasValue && girdi.MesaiBaslangic.Value < klinik.AcilisSaati)
        {
            ModelState.AddModelError(nameof(girdi.MesaiBaslangic),
                $"Mesai başlangıcı klinik açılış saatinden ({klinik.AcilisSaati:HH:mm}) önce olamaz.");
        }

        if (girdi.MesaiBitis.HasValue && girdi.MesaiBitis.Value > klinik.KapanisSaati)
        {
            ModelState.AddModelError(nameof(girdi.MesaiBitis),
                $"Mesai bitişi klinik kapanış saatinden ({klinik.KapanisSaati:HH:mm}) sonra olamaz.");
        }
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