using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Vet_Clinic.Models;

public class KlinikAyarlari
{
    public static readonly DayOfWeek[] HaftaSirasi =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    ];

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Klinik adı 2–120 karakter olmalıdır.")]
    public string KlinikAdi { get; set; } = "Vet-Clinic Veteriner Kliniği";

    public List<DayOfWeek> AcikGunler { get; set; } =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday
    ];

    public TimeOnly AcilisSaati { get; set; } = new TimeOnly(9, 0);

    public TimeOnly KapanisSaati { get; set; } = new TimeOnly(18, 0);

    [JsonIgnore]
    public string CalismaGunleri => CalismaGunleriOzeti();

    public bool GunAcikMi(DayOfWeek gun) => AcikGunler.Contains(gun);

    public string CalismaGunleriOzeti()
    {
        var sirali = HaftaSirasi.Where(g => AcikGunler.Contains(g)).ToList();
        if (sirali.Count == 0) return "Belirtilmedi";
        if (sirali.Count == 7) return "Her Gün";

        var indeksler = sirali.Select(g => Array.IndexOf(HaftaSirasi, g)).ToList();
        bool ardisikMi = indeksler.Count >= 2 &&
                         indeksler[^1] - indeksler[0] == indeksler.Count - 1;

        if (ardisikMi)
        {
            return $"{GunAdiGetir(sirali[0])} - {GunAdiGetir(sirali[^1])}";
        }

        return string.Join(", ", sirali.Select(GunAdiGetir));
    }

    public static string GunAdiGetir(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => gun.ToString()
    };

    public static string GunKisaAdiGetir(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pzt",
        DayOfWeek.Tuesday => "Sal",
        DayOfWeek.Wednesday => "Çar",
        DayOfWeek.Thursday => "Per",
        DayOfWeek.Friday => "Cum",
        DayOfWeek.Saturday => "Cmt",
        DayOfWeek.Sunday => "Paz",
        _ => gun.ToString()
    };
}
