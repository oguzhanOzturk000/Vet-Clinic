using Microsoft.AspNetCore.Mvc;
using Vet_Clinic.DTOs;
using Vet_Clinic.Services;

namespace Vet_Clinic.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
public class VeterinerApiController : ControllerBase
{
    private readonly IKlinikRaporServisi _raporServisi;

    public VeterinerApiController(IKlinikRaporServisi raporServisi)
    {
        _raporServisi = raporServisi;
    }

    // GET /api/veterinerler?uzmanlik=cerrahi&hizmetId=1
    [HttpGet]
    [ProducesResponseType(typeof(List<VeterinerDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinerDto>>> TumunuGetir(
        [FromQuery] string? uzmanlik = null,
        [FromQuery] int? hizmetId = null)
    {
        var liste = await _raporServisi.TumVeterinerleriGetirAsync(uzmanlik, hizmetId);
        return Ok(liste);
    }

    // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-10
    [HttpGet("uygun")]
    [ProducesResponseType(typeof(List<UygunHekimDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<UygunHekimDto>>> UygunHekimleriGetir(
        [FromQuery] int hizmetId,
        [FromQuery] DateOnly tarih)
    {
        if (hizmetId <= 0 || tarih == default)
        {
            return BadRequest(new { mesaj = "Geçerli bir 'hizmetId' ve 'tarih' (YYYY-AA-GG) parametresi göndermelisiniz." });
        }

        var sonuc = await _raporServisi.UygunHekimleriGetirAsync(hizmetId, tarih);
        if (!sonuc.Basarili)
        {
            if (sonuc.HataMesaji!.Contains("bulunamadı", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound(new { mesaj = sonuc.HataMesaji });
            }

            return BadRequest(new { mesaj = sonuc.HataMesaji });
        }

        return Ok(sonuc.Hekimler);
    }
}