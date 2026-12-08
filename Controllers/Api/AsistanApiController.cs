using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Vet_Clinic.Services;

namespace Vet_Clinic.Controllers.Api;

public record AsistanMesajDto(
    [Required(ErrorMessage = "Mesaj boş olamaz.")]
    [StringLength(500, ErrorMessage = "Mesaj en fazla 500 karakter olabilir.")]
    string Mesaj
);

[ApiController]
[Route("api/asistan")]
public class AsistanApiController : ControllerBase
{
    private readonly IKlinikAsistanServisi _asistanServisi;

    public AsistanApiController(IKlinikAsistanServisi asistanServisi)
    {
        _asistanServisi = asistanServisi;
    }

    // POST /api/asistan/sohbet
    [HttpPost("sohbet")]
    [ProducesResponseType(typeof(AsistanYanitDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AsistanYanitDto>> Sohbet([FromBody] AsistanMesajDto girdi)
    {
        var sonuc = await _asistanServisi.YanitUretAsync(girdi.Mesaj, User);
        return Ok(sonuc);
    }
}