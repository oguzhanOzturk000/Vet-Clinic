using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Vet_Clinic.Models;
using Vet_Clinic.Security;

namespace Vet_Clinic.Controllers.Api;

public record TokenIstekDto(
    [Required(ErrorMessage = "E-posta zorunludur.")] string Eposta,
    [Required(ErrorMessage = "Parola zorunludur.")] string Parola
);

[ApiController]
[Route("api/hesap")]
public class HesapApiController : ControllerBase
{
    private readonly UserManager<UygulamaKullanicisi> _userManager;
    private readonly IDataProtectionProvider _dataProtectionProvider;

    public HesapApiController(
        UserManager<UygulamaKullanicisi> userManager,
        IDataProtectionProvider dataProtectionProvider)
    {
        _userManager = userManager;
        _dataProtectionProvider = dataProtectionProvider;
    }

    // POST /api/hesap/token
    [HttpPost("token")]
    public async Task<IActionResult> TokenAl([FromBody] TokenIstekDto girdi)
    {
        var kullanici = await _userManager.FindByEmailAsync(girdi.Eposta.Trim());
        if (kullanici is null || !await _userManager.CheckPasswordAsync(kullanici, girdi.Parola))
        {
            return Unauthorized(new { mesaj = "E-posta veya parola hatalı." });
        }

        var protector = _dataProtectionProvider
            .CreateProtector(McpBearerHandler.TokenAmaci)
            .ToTimeLimitedDataProtector();

        var token = protector.Protect(kullanici.Id, TimeSpan.FromHours(12));
        var roller = await _userManager.GetRolesAsync(kullanici);

        return Ok(new
        {
            token,
            tip = "Bearer",
            gecerlilikSaat = 12,
            kullanici = kullanici.AdSoyad,
            eposta = kullanici.Email,
            roller
        });
    }
}