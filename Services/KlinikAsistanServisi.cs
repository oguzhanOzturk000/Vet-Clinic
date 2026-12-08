using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Vet_Clinic.Services;

public class KlinikAsistanServisi : IKlinikAsistanServisi
{
    private readonly IKlinikRaporServisi _raporServisi;
    private readonly IRandevuServisi _randevuServisi;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public KlinikAsistanServisi(
        IKlinikRaporServisi raporServisi,
        IRandevuServisi randevuServisi,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _raporServisi = raporServisi;
        _randevuServisi = randevuServisi;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<AsistanYanitDto> YanitUretAsync(string mesaj, ClaimsPrincipal kullanici)
    {
        var temizMesaj = mesaj.Trim();
        if (string.IsNullOrWhiteSpace(temizMesaj))
        {
            return new AsistanYanitDto("Size nasıl yardımcı olabilirim?", "Yerleşik Asistan", []);
        }

        // Eğer User Secrets / appsettings içinde Gemini:ApiKey tanımlıysa önce gerçek LLM'i dene
        var geminiApiKey = _configuration["Gemini:ApiKey"];
        if (!string.IsNullOrWhiteSpace(geminiApiKey))
        {
            var llmYanit = await GeminiIleYanitlaAsync(temizMesaj, kullanici, geminiApiKey);
            if (llmYanit is not null)
            {
                return llmYanit;
            }
        }

        // API anahtarı yoksa veya erişilemezse yerleşik akıllı klinik asistanı devreye girer
        return await YerlesikAsistanIleYanitlaAsync(temizMesaj, kullanici);
    }

    private async Task<AsistanYanitDto> YerlesikAsistanIleYanitlaAsync(string mesaj, ClaimsPrincipal kullanici)
    {
        var kucuk = mesaj.ToLower(new CultureInfo("tr-TR"));
        var girisliMi = kullanici.Identity?.IsAuthenticated == true;
        var userId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
        var adminMi = kullanici.IsInRole("Admin");
        var veterinerMi = kullanici.IsInRole("Veteriner");
        var yetkiliMi = adminMi || veterinerMi;

        // 1. Selamlama / Yardım
        if (Regex.IsMatch(kucuk, @"^(merhaba|selam|slm|hey|günaydın|iyi günler|yardım|ne yapabilirsin)\b"))
        {
            return new AsistanYanitDto(
                "Merhaba! Ben Vet-Clinic Yapay Zekâ Asistanı. Size şu konularda doğrudan yardımcı olabilirim:\n" +
                "• \"Hizmetler neler?\" — Klinik hizmetleri ve ücretler\n" +
                "• \"Veterinerler kimler?\" — Hekimler ve mesai saatleri\n" +
                "• \"Yarın uygun saatler neler?\" — Müsait hekim ve saatler\n" +
                "• \"Pamuk'un aşı takvimi ne zaman?\" — Geçmiş ve yaklaşan aşılar\n" +
                "• \"Randevularım neler?\" — Mevcut randevularınız\n" +
                "• \"Pamuk için yarın 10:00'a muayene randevusu oluştur\" — Yeni randevu kaydı",
                "Yerleşik Asistan",
                []);
        }

        // 2. Randevu Oluşturma (Veri yazan işlem)
        if (kucuk.Contains("randevu") && (kucuk.Contains("oluştur") || kucuk.Contains("al") || kucuk.Contains("ayarla") || kucuk.Contains("ekle")))
        {
            if (!girisliMi)
            {
                return new AsistanYanitDto(
                    "Randevu oluşturabilmek için önce hesabınıza giriş yapmanız gerekiyor.",
                    "Yerleşik Asistan",
                    []);
            }

            return await RandevuOlusturmaNiyetiIsleAsync(mesaj, kucuk, userId!, adminMi);
        }

        // 3. Aşı Takvimi Sorgusu
        if (kucuk.Contains("aşı") || kucuk.Contains("asi"))
        {
            if (!girisliMi)
            {
                return new AsistanYanitDto(
                    "Evcil hayvanlarınızın aşı takvimini görebilmek için önce giriş yapmalısınız.",
                    "Yerleşik Asistan",
                    []);
            }

            var hayvanlar = await _raporServisi.KullaniciHayvanlariniGetirAsync(userId, yetkiliMi);
            if (!hayvanlar.Any())
            {
                return new AsistanYanitDto(
                    "Hesabınıza kayıtlı bir evcil hayvan bulunamadı. Önce 'Evcil Hayvanlar' sayfasından kayıt ekleyebilirsiniz.",
                    "Yerleşik Asistan",
                    ["asi_takvimi"]);
            }

            var secilenHayvan = hayvanlar.FirstOrDefault(h =>
                kucuk.Contains(h.Ad.ToLower(new CultureInfo("tr-TR"))));

            if (secilenHayvan is null)
            {
                if (hayvanlar.Count == 1)
                {
                    secilenHayvan = hayvanlar[0];
                }
                else
                {
                    var adlar = string.Join(", ", hayvanlar.Select(h => h.Ad));
                    return new AsistanYanitDto(
                        $"Hangi evcil hayvanın aşı takvimini öğrenmek istiyorsunuz? Kayıtlı hayvanlarınız: {adlar}\nÖrnek: \"{hayvanlar[0].Ad} aşı takvimi\"",
                        "Yerleşik Asistan",
                        ["asi_takvimi"]);
                }
            }

            var asiSonuc = await _raporServisi.AsiTakvimiGetirAsync(secilenHayvan.Id, userId, yetkiliMi);
            if (!asiSonuc.Bulundu || !asiSonuc.Yetkili || asiSonuc.Veri is null)
            {
                return new AsistanYanitDto("Aşı takvimi bilgisine erişilemedi.", "Yerleşik Asistan", ["asi_takvimi"]);
            }

            var sb = new StringBuilder();
            sb.AppendLine($"🐾 {asiSonuc.Veri.EvcilHayvanAdi} ({asiSonuc.Veri.Tur}) Aşı Takvimi:");

            if (asiSonuc.Veri.YaklasanAsilar.Any())
            {
                sb.AppendLine("\n📅 Yaklaşan Aşılar:");
                foreach (var a in asiSonuc.Veri.YaklasanAsilar)
                {
                    sb.AppendLine($"• {a.AsiAdi}: Sonraki doz {a.SonrakiDozTarihi:dd.MM.yyyy}");
                }
            }
            else
            {
                sb.AppendLine("\n📅 Planlanmış yaklaşan aşı bulunmuyor.");
            }

            if (asiSonuc.Veri.GecmisAsilar.Any())
            {
                sb.AppendLine("\n✅ Yapılan Aşılar:");
                foreach (var a in asiSonuc.Veri.GecmisAsilar.Take(5))
                {
                    sb.AppendLine($"• {a.AsiAdi} — Yapıldı: {a.YapildigiTarih:dd.MM.yyyy}");
                }
            }
            else
            {
                sb.AppendLine("\nHenüz kayıtlı geçmiş aşı yok.");
            }

            return new AsistanYanitDto(sb.ToString().Trim(), "Yerleşik Asistan", ["asi_takvimi"]);
        }

        // 4. Uygun Saatler / Müsait Hekimler
        if (kucuk.Contains("uygun") || kucuk.Contains("müsait") || kucuk.Contains("boş saat"))
        {
            var hizmetler = await _raporServisi.TumHizmetleriGetirAsync();
            if (!hizmetler.Any())
            {
                return new AsistanYanitDto("Sistemde tanımlı hizmet bulunamadı.", "Yerleşik Asistan", ["uygun_saatler"]);
            }

            var secilenHizmet = hizmetler.FirstOrDefault(h =>
                kucuk.Contains(h.Ad.ToLower(new CultureInfo("tr-TR")))) ?? hizmetler[0];

            var tarih = TarihCikar(kucuk) ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1));
            var uygunSonuc = await _raporServisi.UygunHekimleriGetirAsync(secilenHizmet.Id, tarih);

            if (!uygunSonuc.Basarili)
            {
                return new AsistanYanitDto(uygunSonuc.HataMesaji!, "Yerleşik Asistan", ["uygun_saatler"]);
            }

            if (!uygunSonuc.Hekimler.Any())
            {
                return new AsistanYanitDto(
                    $"{tarih:dd.MM.yyyy} tarihinde '{secilenHizmet.Ad}' hizmeti için uygun saat bulunamadı.",
                    "Yerleşik Asistan",
                    ["uygun_saatler"]);
            }

            var sb = new StringBuilder();
            sb.AppendLine($"🗓️ {tarih:dd.MM.yyyy} — {secilenHizmet.Ad} ({secilenHizmet.SureDakika} dk) Uygun Saatler:");
            foreach (var h in uygunSonuc.Hekimler)
            {
                var saatler = string.Join(", ", h.UygunSaatler.Take(8));
                if (h.UygunSaatler.Count > 8) saatler += $" (+{h.UygunSaatler.Count - 8} saat daha)";
                sb.AppendLine($"• {h.AdSoyad} ({h.UzmanlikAlani}): {saatler}");
            }

            return new AsistanYanitDto(sb.ToString().Trim(), "Yerleşik Asistan", ["uygun_saatler"]);
        }

        // 5. Randevularım
        if (kucuk.Contains("randevu"))
        {
            if (!girisliMi)
            {
                return new AsistanYanitDto(
                    "Randevularınızı görüntülemek için önce hesabınıza giriş yapmanız gerekiyor.",
                    "Yerleşik Asistan",
                    []);
            }

            var randevular = await _raporServisi.KullaniciRandevulariniGetirAsync(userId, adminMi, veterinerMi);
            if (!randevular.Any())
            {
                return new AsistanYanitDto("Kayıtlı randevunuz bulunmuyor.", "Yerleşik Asistan", ["randevularim"]);
            }

            var sb = new StringBuilder();
            sb.AppendLine($"📋 Randevularınız (Son {Math.Min(randevular.Count, 5)} kayıt):");
            foreach (var r in randevular.Take(5))
            {
                sb.AppendLine($"• {r.RandevuTarihi:dd.MM.yyyy HH:mm} — {r.EvcilHayvanAdi} | {r.HizmetAdi} | {r.VeterinerAdi} [{r.Durum}]");
            }

            return new AsistanYanitDto(sb.ToString().Trim(), "Yerleşik Asistan", ["randevularim"]);
        }

        // 6. Evcil Hayvanlarım
        if (kucuk.Contains("hayvan") || kucuk.Contains("kedi") || kucuk.Contains("köpek"))
        {
            if (!girisliMi)
            {
                return new AsistanYanitDto("Kayıtlı evcil hayvanlarınızı görmek için giriş yapmalısınız.", "Yerleşik Asistan", []);
            }

            var hayvanlar = await _raporServisi.KullaniciHayvanlariniGetirAsync(userId, yetkiliMi);
            if (!hayvanlar.Any())
            {
                return new AsistanYanitDto("Henüz kayıtlı bir evcil hayvanınız yok.", "Yerleşik Asistan", []);
            }

            var sb = new StringBuilder();
            sb.AppendLine("🐾 Kayıtlı Evcil Hayvanlar:");
            foreach (var h in hayvanlar)
            {
                sb.AppendLine($"• {h.Ad} ({h.Tur}{(string.IsNullOrWhiteSpace(h.Irk) ? "" : " - " + h.Irk)}, {h.Kilo:0.#} kg)");
            }

            return new AsistanYanitDto(sb.ToString().Trim(), "Yerleşik Asistan", []);
        }

        // 7. Hizmetler ve Fiyatlar
        if (kucuk.Contains("hizmet") || kucuk.Contains("fiyat") || kucuk.Contains("ücret") || kucuk.Contains("muayene"))
        {
            var hizmetler = await _raporServisi.TumHizmetleriGetirAsync();
            if (!hizmetler.Any())
            {
                return new AsistanYanitDto("Henüz tanımlı bir klinik hizmeti bulunmuyor.", "Yerleşik Asistan", ["hizmetleri_listele"]);
            }

            var sb = new StringBuilder();
            sb.AppendLine("🩺 Klinik Hizmetleri ve Ücretler:");
            foreach (var h in hizmetler)
            {
                sb.AppendLine($"• {h.Ad} — {h.SureDakika} dk | {h.Ucret:N2} ₺");
            }

            return new AsistanYanitDto(sb.ToString().Trim(), "Yerleşik Asistan", ["hizmetleri_listele"]);
        }

        // 8. Veteriner Hekimler
        if (kucuk.Contains("veteriner") || kucuk.Contains("hekim") || kucuk.Contains("doktor"))
        {
            var veterinerler = await _raporServisi.TumVeterinerleriGetirAsync();
            if (!veterinerler.Any())
            {
                return new AsistanYanitDto("Sistemde kayıtlı veteriner hekim bulunamadı.", "Yerleşik Asistan", []);
            }

            var sb = new StringBuilder();
            sb.AppendLine("👨‍⚕️ Veteriner Hekimlerimiz:");
            foreach (var v in veterinerler)
            {
                var hizmetMetin = v.Hizmetler.Any() ? string.Join(", ", v.Hizmetler) : "Belirtilmedi";
                sb.AppendLine($"• {v.AdSoyad} ({v.UzmanlikAlani}) — Mesai: {v.MesaiBaslangic}-{v.MesaiBitis} | Hizmetler: {hizmetMetin}");
            }

            return new AsistanYanitDto(sb.ToString().Trim(), "Yerleşik Asistan", []);
        }

        // Anlaşılamayan mesaj için rehberlik
        return new AsistanYanitDto(
            "Tam olarak neyi sorgulamak istediğinizi anlayamadım. Şu örneklerden birini deneyebilirsiniz:\n" +
            "• \"Hizmetler ve ücretler neler?\"\n" +
            "• \"Yarın uygun saatler neler?\"\n" +
            "• \"Aşı takvimi\"\n" +
            "• \"Randevularım neler?\"\n" +
            "• \"Pamuk için yarın 10:00'a genel muayene randevusu al\"",
            "Yerleşik Asistan",
            []);
    }

    private async Task<AsistanYanitDto> RandevuOlusturmaNiyetiIsleAsync(
        string mesaj, string kucuk, string userId, bool adminMi)
    {
        var hayvanlar = await _raporServisi.KullaniciHayvanlariniGetirAsync(userId, adminMi);
        if (!hayvanlar.Any())
        {
            return new AsistanYanitDto(
                "Randevu oluşturmak için önce hesabınıza bir evcil hayvan eklemelisiniz.",
                "Yerleşik Asistan",
                ["randevu_olustur"]);
        }

        var secilenHayvan = hayvanlar.FirstOrDefault(h =>
            kucuk.Contains(h.Ad.ToLower(new CultureInfo("tr-TR"))))
            ?? (hayvanlar.Count == 1 ? hayvanlar[0] : null);

        if (secilenHayvan is null)
        {
            var adlar = string.Join(", ", hayvanlar.Select(h => h.Ad));
            return new AsistanYanitDto(
                $"Hangi evcil hayvan için randevu alalım? ({adlar})\nÖrnek: \"{hayvanlar[0].Ad} için yarın 10:00'a muayene randevusu oluştur\"",
                "Yerleşik Asistan",
                ["randevu_olustur"]);
        }

        var saat = SaatCikar(kucuk);
        if (!saat.HasValue)
        {
            return new AsistanYanitDto(
                $"Randevu saati belirtmediniz. Örnek yazım:\n\"{secilenHayvan.Ad} için yarın 10:00'a muayene randevusu oluştur\"",
                "Yerleşik Asistan",
                ["randevu_olustur"]);
        }

        var tarih = TarihCikar(kucuk) ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        var randevuTarihi = tarih.ToDateTime(saat.Value);

        var hizmetler = await _raporServisi.TumHizmetleriGetirAsync();
        if (!hizmetler.Any())
        {
            return new AsistanYanitDto("Sistemde tanımlı hizmet bulunamadı.", "Yerleşik Asistan", ["randevu_olustur"]);
        }

        var secilenHizmet = hizmetler.FirstOrDefault(h =>
            kucuk.Contains(h.Ad.ToLower(new CultureInfo("tr-TR")))) ?? hizmetler[0];

        var veterinerler = await _raporServisi.TumVeterinerleriGetirAsync(hizmetId: secilenHizmet.Id);
        if (!veterinerler.Any())
        {
            return new AsistanYanitDto(
                $"'{secilenHizmet.Ad}' hizmetini veren bir veteriner hekim bulunamadı.",
                "Yerleşik Asistan",
                ["randevu_olustur"]);
        }

        var secilenVeteriner = veterinerler.FirstOrDefault(v =>
            kucuk.Contains(v.AdSoyad.ToLower(new CultureInfo("tr-TR")))) ?? veterinerler[0];

        var sonuc = await _randevuServisi.OlusturAsync(
            secilenHayvan.Id,
            secilenVeteriner.Id,
            secilenHizmet.Id,
            randevuTarihi);

        if (!sonuc.Basarili)
        {
            return new AsistanYanitDto(
                $"⚠️ Randevu oluşturulamadı:\n{sonuc.Mesaj}",
                "Yerleşik Asistan",
                ["randevu_olustur"]);
        }

        return new AsistanYanitDto(
            $"✅ Randevunuz 'Bekliyor' durumunda oluşturuldu!\n" +
            $"• Hasta: {secilenHayvan.Ad}\n" +
            $"• Hizmet: {secilenHizmet.Ad} ({secilenHizmet.SureDakika} dk — {secilenHizmet.Ucret:N2} ₺)\n" +
            $"• Hekim: {secilenVeteriner.AdSoyad}\n" +
            $"• Tarih/Saat: {randevuTarihi:dd.MM.yyyy HH:mm}",
            "Yerleşik Asistan",
            ["randevu_olustur"]);
    }

    // Opsiyonel: User Secrets'ta Gemini:ApiKey varsa klinik bağlamıyla Gemini API'ye sorar
    private async Task<AsistanYanitDto?> GeminiIleYanitlaAsync(string mesaj, ClaimsPrincipal kullanici, string apiKey)
    {
        try
        {
            var girisliMi = kullanici.Identity?.IsAuthenticated == true;
            var userId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
            var adminMi = kullanici.IsInRole("Admin");
            var veterinerMi = kullanici.IsInRole("Veteriner");
            var yetkiliMi = adminMi || veterinerMi;

            var baglam = new StringBuilder();
            baglam.AppendLine($"Bugünün tarihi: {DateTime.Now:dd.MM.yyyy HH:mm}");
            baglam.AppendLine("Klinik Hizmetleri: " + JsonSerializer.Serialize(await _raporServisi.TumHizmetleriGetirAsync()));
            baglam.AppendLine("Veterinerler: " + JsonSerializer.Serialize(await _raporServisi.TumVeterinerleriGetirAsync()));

            if (girisliMi)
            {
                var hayvanlar = await _raporServisi.KullaniciHayvanlariniGetirAsync(userId, yetkiliMi);
                baglam.AppendLine("Kullanıcının Hayvanları: " + JsonSerializer.Serialize(hayvanlar));
                baglam.AppendLine("Kullanıcının Randevuları: " + JsonSerializer.Serialize(
                    await _raporServisi.KullaniciRandevulariniGetirAsync(userId, adminMi, veterinerMi)));
            }

            var sistemTalimati =
                "Sen Vet-Clinic Veteriner Kliniği yapay zekâ asistanısın. Kısa, nazik ve Türkçe yanıt ver. " +
                "Yalnızca aşağıda verilen güncel klinik verilerine dayanarak cevap ver; uydurma veri üretme.\n\n" +
                baglam;

            var client = _httpClientFactory.CreateClient();
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";

            var istekGovdesi = new
            {
                systemInstruction = new { parts = new[] { new { text = sistemTalimati } } },
                contents = new[] { new { role = "user", parts = new[] { new { text = mesaj } } } }
            };

            using var content = new StringContent(JsonSerializer.Serialize(istekGovdesi), Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(url, content);
            if (!response.IsSuccessStatusCode) return null;

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var metin = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            if (string.IsNullOrWhiteSpace(metin)) return null;
            return new AsistanYanitDto(metin.Trim(), "Gemini AI", ["klinik_verisi"]);
        }
        catch
        {
            return null;
        }
    }

    private static DateOnly? TarihCikar(string metin)
    {
        if (metin.Contains("bugün") || metin.Contains("bugun"))
            return DateOnly.FromDateTime(DateTime.Today);

        if (metin.Contains("yarın") || metin.Contains("yarin"))
            return DateOnly.FromDateTime(DateTime.Today.AddDays(1));

        var iso = Regex.Match(metin, @"\b(\d{4})-(\d{2})-(\d{2})\b");
        if (iso.Success && DateOnly.TryParse(iso.Value, out var isoTarih))
            return isoTarih;

        var tr = Regex.Match(metin, @"\b(\d{1,2})\.(\d{1,2})\.(\d{4})\b");
        if (tr.Success && DateOnly.TryParseExact(tr.Value, "d.M.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var trTarih))
            return trTarih;

        return null;
    }

    private static TimeOnly? SaatCikar(string metin)
    {
        var eslesme = Regex.Match(metin, @"\b([01]?\d|2[0-3]):([0-5]\d)\b");
        if (eslesme.Success && TimeOnly.TryParseExact(eslesme.Value, "H:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var saat))
            return saat;

        return null;
    }
}