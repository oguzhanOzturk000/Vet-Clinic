using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vet_Clinic.DTOs;
using Vet_Clinic.Services;

namespace Vet_Clinic.Controllers.Api;

[ApiController]
[Route("api/raporlar")]
public class RaporApiController : ControllerBase
{
    private readonly IKlinikRaporServisi _raporServisi;

    public RaporApiController(IKlinikRaporServisi raporServisi)
    {
        _raporServisi = raporServisi;
    }

    // GET /api/raporlar/asi-takvimi/1
    [HttpGet("asi-takvimi/{hayvanId:int}")]
    [Authorize]
    [ProducesResponseType(typeof(AsiTakvimiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimiGetir(int hayvanId)
    {
        var aktifKullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var yetkiliPersonelMi = User.IsInRole("Admin") || User.IsInRole("Veteriner");

        var sonuc = await _raporServisi.AsiTakvimiGetirAsync(hayvanId, aktifKullaniciId, yetkiliPersonelMi);

        if (!sonuc.Bulundu)
        {
            return NotFound(new { mesaj = "Belirtilen evcil hayvan bulunamadı." });
        }

        if (!sonuc.Yetkili)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { mesaj = "Bu evcil hayvanın aşı takvimini görüntüleme yetkiniz yok." });
        }

        return Ok(sonuc.Veri);
    }

    // GET /api/raporlar/hizmet-ciro
    [HttpGet("hizmet-ciro")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(List<HizmetCiroRaporuDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<HizmetCiroRaporuDto>>> HizmetCiroRaporu()
    {
        var rapor = await _raporServisi.HizmetCiroRaporuGetirAsync();
        return Ok(rapor);
    }
}