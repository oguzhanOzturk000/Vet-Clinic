namespace Vet_Clinic.DTOs;

public record VeterinerDto(
    int Id,
    string AdSoyad,
    string UzmanlikAlani,
    string MesaiBaslangic,
    string MesaiBitis,
    List<string> Hizmetler
);

public record UygunHekimDto(
    int VeterinerId,
    string AdSoyad,
    string UzmanlikAlani,
    string MesaiAraligi,
    List<string> UygunSaatler
);