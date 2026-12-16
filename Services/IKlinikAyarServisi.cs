using Vet_Clinic.Models;

namespace Vet_Clinic.Services;

public interface IKlinikAyarServisi
{
    KlinikAyarlari Getir();
    Task GuncelleAsync(KlinikAyarlari yeniAyarlar);
}
