using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Data;
using Vet_Clinic.DTOs;
using Vet_Clinic.Models;
using Vet_Clinic.Services;

namespace Vet_Clinic.Controllers.Api;

[ApiController]
[Route("api/randevular")]
[Authorize]
public class RandevuApiController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IRandevuServisi _randevuServisi;
    private readonly IKlinikRaporServisi _raporServisi;

    public RandevuApiController(
        AppDbContext context,
        IRandevuServisi randevuServisi,
        IKlinikRaporServisi raporServisi)
    {
        _context = context;
        _randevuServisi = randevuServisi;
        _raporServisi = raporServisi;
    }

    private string AktifKullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // GET /api/randevular/5
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RandevuOzetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuOzetDto>> Getir(int id)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu is null)
        {
            return NotFound(new { mesaj = "Randevu bulunamadı." });
        }

        bool erisimVarMi = User.IsInRole("Admin")
            || (User.IsInRole("Veteriner") && randevu.Veteriner?.KullaniciId == AktifKullaniciId)
            || (randevu.EvcilHayvan != null && randevu.EvcilHayvan.SahipId == AktifKullaniciId && randevu.Durum != RandevuDurumu.IptalEdildi);

        if (!erisimVarMi)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { mesaj = "Bu randevuyu görüntüleme yetkiniz yok." });
        }

        var ozet = await _raporServisi.RandevuOzetGetirAsync(id);
        return Ok(ozet);
    }

    // POST /api/randevular
    [HttpPost]
    [ProducesResponseType(typeof(RandevuOzetDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuOzetDto>> Olustur([FromBody] RandevuOlusturApiDto girdi)
    {
        var hayvan = await _context.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == girdi.EvcilHayvanId!.Value);

        if (hayvan is null)
        {
            return NotFound(new { mesaj = "Seçilen evcil hayvan bulunamadı." });
        }

        if (!User.IsInRole("Admin") && hayvan.SahipId != AktifKullaniciId)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { mesaj = "Yalnızca kendi evcil hayvanınız için randevu oluşturabilirsiniz." });
        }

        var sonuc = await _randevuServisi.OlusturAsync(
            girdi.EvcilHayvanId!.Value,
            girdi.VeterinerId!.Value,
            girdi.HizmetId!.Value,
            girdi.RandevuTarihi!.Value);

        if (!sonuc.Basarili)
        {
            return BadRequest(new { mesaj = sonuc.Mesaj });
        }

        var ozet = await _raporServisi.RandevuOzetGetirAsync(sonuc.Randevu!.Id);
        return CreatedAtAction(nameof(Getir), new { id = sonuc.Randevu!.Id }, ozet);
    }
}