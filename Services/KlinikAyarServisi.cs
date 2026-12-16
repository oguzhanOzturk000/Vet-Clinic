using System.Text.Json;
using Vet_Clinic.Models;

namespace Vet_Clinic.Services;

public class KlinikAyarServisi : IKlinikAyarServisi
{
    private static readonly JsonSerializerOptions JsonAyarlari = new() { WriteIndented = true };
    private readonly string _dosyaYolu;
    private readonly IConfiguration _configuration;
    private readonly object _kilit = new();

    public KlinikAyarServisi(IWebHostEnvironment env, IConfiguration configuration)
    {
        _configuration = configuration;
        _dosyaYolu = Path.Combine(env.ContentRootPath, "Data", "klinik-ayarlari.json");
    }

    public KlinikAyarlari Getir()
    {
        lock (_kilit)
        {
            if (File.Exists(_dosyaYolu))
            {
                try
                {
                    var json = File.ReadAllText(_dosyaYolu);
                    var kayitli = JsonSerializer.Deserialize<KlinikAyarlari>(json);
                    if (kayitli is not null && kayitli.KapanisSaati > kayitli.AcilisSaati)
                    {
                        return kayitli;
                    }
                }
                catch
                {
                    // Bozuk JSON durumunda varsayılan yapılandırmaya dön
                }
            }
        }

        return VarsayilanlariGetir();
    }

    public Task GuncelleAsync(KlinikAyarlari yeniAyarlar)
    {
        lock (_kilit)
        {
            var dizin = Path.GetDirectoryName(_dosyaYolu);
            if (!string.IsNullOrEmpty(dizin))
            {
                Directory.CreateDirectory(dizin);
            }

            var json = JsonSerializer.Serialize(yeniAyarlar, JsonAyarlari);
            File.WriteAllText(_dosyaYolu, json);
        }

        return Task.CompletedTask;
    }

    private KlinikAyarlari VarsayilanlariGetir()
    {
        var bolum = _configuration.GetSection("KlinikAyarlari");
        var ayar = new KlinikAyarlari
        {
            KlinikAdi = bolum["KlinikAdi"] ?? "Vet-Clinic Veteriner Kliniği",
            CalismaGunleri = bolum["CalismaGunleri"] ?? "Pazartesi - Cumartesi"
        };

        if (TimeOnly.TryParse(bolum["AcilisSaati"], out var acilis))
        {
            ayar.AcilisSaati = acilis;
        }

        if (TimeOnly.TryParse(bolum["KapanisSaati"], out var kapanis))
        {
            ayar.KapanisSaati = kapanis;
        }

        return ayar;
    }
}
