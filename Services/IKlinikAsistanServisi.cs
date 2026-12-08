using System.Security.Claims;

namespace Vet_Clinic.Services;

public record AsistanYanitDto(
    string Yanit,
    string Mod,
    List<string> KullanilanAraclar
);

public interface IKlinikAsistanServisi
{
    Task<AsistanYanitDto> YanitUretAsync(string mesaj, ClaimsPrincipal kullanici);
}