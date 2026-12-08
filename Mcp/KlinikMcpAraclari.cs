using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using Vet_Clinic.Services;

namespace Vet_Clinic.Mcp;

[McpServerToolType]
public sealed class KlinikMcpAraclari
{
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IKlinikRaporServisi _raporServisi;
    private readonly IRandevuServisi _randevuServisi;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public KlinikMcpAraclari(
        IKlinikRaporServisi raporServisi,
        IRandevuServisi randevuServisi,
        IHttpContextAccessor httpContextAccessor)
    {
        _raporServisi = raporServisi;
        _randevuServisi = randevuServisi;
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? AktifKullanici => _httpContextAccessor.HttpContext?.User;
    private string? AktifKullaniciId => AktifKullanici?.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool AdminMi => AktifKullanici?.IsInRole("Admin") == true;
    private bool VeterinerMi => AktifKullanici?.IsInRole("Veteriner") == true;
    private bool YetkiliPersonelMi => AdminMi || VeterinerMi;

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Klinikte sunulan tüm veteriner hizmetlerini (ID, ad, süre ve ücret) listeler.")]
    public async Task<string> HizmetleriListeleAsync()
    {
        var hizmetler = await _raporServisi.TumHizmetleriGetirAsync();
        return JsonSerializer.Serialize(new
        {
            basarili = true,
            toplam = hizmetler.Count,
            hizmetler
        }, JsonAyarlari);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmet ve tarih (YYYY-AA-GG) için müsait veteriner hekimleri ve boş saat dilimlerini getirir.")]
    public async Task<string> UygunSaatlerAsync(
        [Description("Hizmet ID değeri (ör. 1). Bilinmiyorsa önce hizmetleri_listele aracını çağırın.")] int hizmetId,
        [Description("Sorgulanacak tarih (YYYY-AA-GG formatında, ör. 2026-12-10).")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var secilenTarih))
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = "Tarih formatı geçersiz. Lütfen 'YYYY-AA-GG' formatında girin (ör. 2026-12-10)."
            }, JsonAyarlari);
        }

        var sonuc = await _raporServisi.UygunHekimleriGetirAsync(hizmetId, secilenTarih);
        if (!sonuc.Basarili)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = sonuc.HataMesaji
            }, JsonAyarlari);
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            tarih = secilenTarih.ToString("yyyy-MM-dd"),
            hizmetId,
            uygunHekimler = sonuc.Hekimler
        }, JsonAyarlari);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının kendi evcil hayvanının (Admin/Veteriner için ilgili hayvanın) geçmiş ve yaklaşan aşı takvimini getirir.")]
    public async Task<string> AsiTakvimiAsync(
        [Description("Evcil hayvanın adı (ör. Pamuk).")] string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(AktifKullaniciId))
        {
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Yetkisiz erişim." }, JsonAyarlari);
        }

        var sonuc = await _raporServisi.AsiTakvimiGetirAdIleAsync(hayvanAdi, AktifKullaniciId, YetkiliPersonelMi);
        if (!sonuc.Bulundu)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = sonuc.HataMesaji ?? "Evcil hayvan bulunamadı."
            }, JsonAyarlari);
        }

        if (!sonuc.Yetkili)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = "Bu evcil hayvanın aşı takvimine erişim yetkiniz bulunmamaktadır."
            }, JsonAyarlari);
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            asiTakvimi = sonuc.Veri
        }, JsonAyarlari);
    }

    [McpServerTool(Name = "randevularim")]
    [Description("Giriş yapan kullanıcının rolüne göre (Üye kendi hayvanlarının, Veteriner kendisine atanan, Admin tüm) randevularını listeler.")]
    public async Task<string> RandevularimAsync()
    {
        if (string.IsNullOrWhiteSpace(AktifKullaniciId))
        {
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Yetkisiz erişim." }, JsonAyarlari);
        }

        var randevular = await _raporServisi.KullaniciRandevulariniGetirAsync(AktifKullaniciId, AdminMi, VeterinerMi);
        return JsonSerializer.Serialize(new
        {
            basarili = true,
            toplam = randevular.Count,
            randevular
        }, JsonAyarlari);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının kendi evcil hayvanı için mesai ve çakışma kontrollerinden geçirerek 'Bekliyor' durumunda yeni randevu oluşturur.")]
    public async Task<string> RandevuOlusturAsync(
        [Description("Randevu alınacak evcil hayvanın adı (ör. Pamuk).")] string hayvanAdi,
        [Description("Veteriner hekimin ID değeri.")] int veterinerId,
        [Description("Alınacak hizmetin ID değeri.")] int hizmetId,
        [Description("Randevu tarih ve saati (YYYY-AA-GG HH:mm veya ISO formatında, ör. 2026-12-12 10:00).")] string tarihSaat)
    {
        if (string.IsNullOrWhiteSpace(AktifKullaniciId))
        {
            return JsonSerializer.Serialize(new { basarili = false, mesaj = "Yetkisiz erişim." }, JsonAyarlari);
        }

        string[] formatlar = ["yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "dd.MM.yyyy HH:mm"];
        if (!DateTime.TryParseExact(tarihSaat.Trim(), formatlar, CultureInfo.InvariantCulture, DateTimeStyles.None, out var randevuTarihi)
            && !DateTime.TryParse(tarihSaat.Trim(), new CultureInfo("tr-TR"), DateTimeStyles.None, out randevuTarihi))
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = "Tarih/saat formatı anlaşılamadı. Lütfen 'YYYY-AA-GG HH:mm' formatında girin (ör. 2026-12-12 10:00)."
            }, JsonAyarlari);
        }

        // Üye yalnızca kendi hayvanına randevu alabilir (Admin tüm hayvanlar adına oluşturabilir)
        var hayvanArama = await _raporServisi.HayvanBulAdIleAsync(hayvanAdi, AktifKullaniciId, AdminMi);
        if (!hayvanArama.Bulundu || !hayvanArama.EvcilHayvanId.HasValue)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = hayvanArama.HataMesaji ?? "Evcil hayvan bulunamadı."
            }, JsonAyarlari);
        }

        // MVC ve REST API ile birebir aynı iş kuralları servisi çağrılır
        var sonuc = await _randevuServisi.OlusturAsync(
            hayvanArama.EvcilHayvanId.Value,
            veterinerId,
            hizmetId,
            randevuTarihi);

        if (!sonuc.Basarili || sonuc.Randevu is null)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = sonuc.Mesaj
            }, JsonAyarlari);
        }

        var ozet = await _raporServisi.RandevuOzetGetirAsync(sonuc.Randevu.Id);
        return JsonSerializer.Serialize(new
        {
            basarili = true,
            mesaj = sonuc.Mesaj,
            randevu = ozet
        }, JsonAyarlari);
    }
}