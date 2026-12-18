using System.Text.Json;
using System.Text.Json.Serialization;
using Vet_Clinic.Models;

namespace Vet_Clinic.Services;

public class KlinikAyarServisi : IKlinikAyarServisi
{
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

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
                    var kayitli = JsonSerializer.Deserialize<KlinikAyarlari>(json, JsonAyarlari);
                    if (kayitli is not null && kayitli.KapanisSaati > kayitli.AcilisSaati)
                    {
                        kayitli.AcikGunler = GunleriDuzenle(kayitli.AcikGunler);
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
        yeniAyarlar.AcikGunler = GunleriDuzenle(yeniAyarlar.AcikGunler);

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
            KlinikAdi = bolum["KlinikAdi"] ?? "Vet-Clinic Veteriner Kliniği"
        };

        var yapilandirilmisGunler = bolum.GetSection("AcikGunler").Get<List<string>>();
        if (yapilandirilmisGunler is { Count: > 0 })
        {
            var cozumlenen = yapilandirilmisGunler
                .Select(g => Enum.TryParse<DayOfWeek>(g, ignoreCase: true, out var gun) ? (DayOfWeek?)gun : null)
                .Where(g => g.HasValue)
                .Select(g => g!.Value)
                .ToList();

            ayar.AcikGunler = GunleriDuzenle(cozumlenen);
        }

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

    private static List<DayOfWeek> GunleriDuzenle(IEnumerable<DayOfWeek>? gunler)
    {
        var secili = gunler?
            .Where(g => Enum.IsDefined(typeof(DayOfWeek), g))
            .ToHashSet();

        if (secili is null || secili.Count == 0)
        {
            return
            [
                DayOfWeek.Monday,
                DayOfWeek.Tuesday,
                DayOfWeek.Wednesday,
                DayOfWeek.Thursday,
                DayOfWeek.Friday,
                DayOfWeek.Saturday
            ];
        }

        return KlinikAyarlari.HaftaSirasi.Where(secili.Contains).ToList();
    }
}
