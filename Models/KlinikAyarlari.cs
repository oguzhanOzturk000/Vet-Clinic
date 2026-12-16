using System.ComponentModel.DataAnnotations;

namespace Vet_Clinic.Models;

public class KlinikAyarlari
{
    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Klinik adı 2–120 karakter olmalıdır.")]
    public string KlinikAdi { get; set; } = "Vet-Clinic Veteriner Kliniği";

    [Required(ErrorMessage = "Çalışma günleri zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Çalışma günleri 2–100 karakter olmalıdır.")]
    public string CalismaGunleri { get; set; } = "Pazartesi - Cumartesi";

    public TimeOnly AcilisSaati { get; set; } = new TimeOnly(9, 0);

    public TimeOnly KapanisSaati { get; set; } = new TimeOnly(18, 0);
}
