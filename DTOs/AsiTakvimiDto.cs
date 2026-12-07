namespace Vet_Clinic.DTOs;

public record AsiKaydiDto(
    int Id,
    string AsiAdi,
    DateOnly YapildigiTarih,
    DateOnly? SonrakiDozTarihi,
    bool YaklasanDozMu
);

public record AsiTakvimiDto(
    int EvcilHayvanId,
    string EvcilHayvanAdi,
    string Tur,
    List<AsiKaydiDto> GecmisAsilar,
    List<AsiKaydiDto> YaklasanAsilar
);