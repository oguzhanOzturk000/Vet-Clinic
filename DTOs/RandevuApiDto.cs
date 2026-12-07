using System.ComponentModel.DataAnnotations;

namespace Vet_Clinic.DTOs;

public record RandevuOlusturApiDto
{
    [Required(ErrorMessage = "EvcilHayvanId alanı zorunludur.")]
    public int? EvcilHayvanId { get; init; }

    [Required(ErrorMessage = "VeterinerId alanı zorunludur.")]
    public int? VeterinerId { get; init; }

    [Required(ErrorMessage = "HizmetId alanı zorunludur.")]
    public int? HizmetId { get; init; }

    [Required(ErrorMessage = "RandevuTarihi alanı zorunludur.")]
    public DateTime? RandevuTarihi { get; init; }
}

public record RandevuOzetDto(
    int Id,
    DateTime RandevuTarihi,
    int SureDakika,
    decimal Ucret,
    string Durum,
    string EvcilHayvanAdi,
    string VeterinerAdi,
    string HizmetAdi
);