using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Vet_Clinic.Models;
using Vet_Clinic.ViewModels;

namespace Vet_Clinic.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<UygulamaKullanicisi> _userManager;
    private readonly SignInManager<UygulamaKullanicisi> _signInManager;

    public HesapController(
        UserManager<UygulamaKullanicisi> userManager,
        SignInManager<UygulamaKullanicisi> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // KAYIT OL (GET)
    [HttpGet]
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new KayitVM());
    }

    // KAYIT OL (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitVM girdi)
    {
        if (!ModelState.IsValid)
        {
            return View(girdi);
        }

        var yeniKullanici = new UygulamaKullanicisi
        {
            UserName = girdi.Eposta.Trim(),
            Email = girdi.Eposta.Trim(),
            AdSoyad = girdi.AdSoyad.Trim()
        };

        var sonuc = await _userManager.CreateAsync(yeniKullanici, girdi.Parola);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
            {
                var mesaj = hata.Code switch
                {
                    "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta adresi zaten kayıtlı.",
                    _ => hata.Description
                };
                ModelState.AddModelError(string.Empty, mesaj);
            }
            return View(girdi);
        }

        // Yeni üyeye varsayılan olarak "Uye" rolünü ata
        await _userManager.AddToRoleAsync(yeniKullanici, "Uye");
        await _signInManager.SignInAsync(yeniKullanici, isPersistent: false);

        TempData["Basari"] = $"Hoş geldiniz, {yeniKullanici.AdSoyad}! Kaydınız oluşturuldu.";
        return RedirectToAction("Index", "Home");
    }

    // GİRİŞ YAP (GET)
    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new GirisVM());
    }

    // GİRİŞ YAP (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisVM girdi, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(girdi);
        }

        var sonuc = await _signInManager.PasswordSignInAsync(
            girdi.Eposta.Trim(),
            girdi.Parola,
            girdi.BeniHatirla,
            lockoutOnFailure: false);

        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya parola hatalı.");
            return View(girdi);
        }

        TempData["Basari"] = "Başarıyla giriş yaptınız.";

        // Open Redirect saldırılarına karşı sadece yerel adreslere yönlendir
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    // ÇIKIŞ YAP (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        TempData["Basari"] = "Oturumunuz kapatıldı.";
        return RedirectToAction("Index", "Home");
    }

    // ERİŞİM REDDEDİLDİ (GET)
    [HttpGet]
    public IActionResult ErisimReddedildi()
    {
        return View();
    }
}