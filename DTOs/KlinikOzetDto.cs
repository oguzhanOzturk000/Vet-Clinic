namespace Vet_Clinic.DTOs;

public record HizmetOzetDto(
    int Id,
    string Ad,
    int SureDakika,
    decimal Ucret
);

public record EvcilHayvanOzetDto(
    int Id,
    string Ad,
    string Tur,
    string? Irk,
    decimal Kilo
);