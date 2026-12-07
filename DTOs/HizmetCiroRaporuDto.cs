namespace Vet_Clinic.DTOs;

public record HizmetCiroRaporuDto(
    int HizmetId,
    string HizmetAdi,
    int ToplamRandevuSayisi,
    int TamamlananRandevuSayisi,
    decimal ToplamCiro
);