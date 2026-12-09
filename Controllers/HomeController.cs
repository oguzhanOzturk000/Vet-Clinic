using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Vet_Clinic.Models;
using Vet_Clinic.Services;
using Vet_Clinic.ViewModels;

namespace Vet_Clinic.Controllers;

public class HomeController : Controller
{
    private readonly IKlinikRaporServisi _raporServisi;

    public HomeController(IKlinikRaporServisi raporServisi)
    {
        _raporServisi = raporServisi;
    }

    public async Task<IActionResult> Index()
    {
        var hizmetler = await _raporServisi.TumHizmetleriGetirAsync();
        var veterinerler = await _raporServisi.TumVeterinerleriGetirAsync();

        var model = new AnaSayfaViewModel
        {
            Hizmetler = hizmetler.Take(6).ToList(),
            Veterinerler = veterinerler.Take(4).ToList(),
            ToplamHizmetSayisi = hizmetler.Count,
            ToplamVeterinerSayisi = veterinerler.Count
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}