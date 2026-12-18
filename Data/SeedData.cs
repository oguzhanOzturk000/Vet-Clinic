using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Models;

namespace Vet_Clinic.Data;

public static class SeedData
{
    public static async Task BaslatAsync(IServiceProvider servisSaglayici)
    {
        using var scope = servisSaglayici.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<UygulamaKullanicisi>>();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // 0. Bekleyen EF Core migration'ları otomatik uygula
        await context.Database.MigrateAsync();

        // 1. Roller yoksa oluştur
        string[] roller = ["Admin", "Veteriner", "Uye"];
        foreach (var rol in roller)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        // 2. Varsayılan Admin hesabı (Ödev yönergesi: ogrencinumarasi@sakarya.edu.tr / sau)
        const string adminEmail = "b231210071@sakarya.edu.tr";
        var adminKullanici = await userManager.FindByEmailAsync(adminEmail);
        if (adminKullanici is null)
        {
            adminKullanici = new UygulamaKullanicisi
            {
                UserName = adminEmail,
                Email = adminEmail,
                AdSoyad = "Sistem Yöneticisi",
                EmailConfirmed = true
            };

            var sonuc = await userManager.CreateAsync(adminKullanici, "sau");
            if (sonuc.Succeeded)
            {
                await userManager.AddToRoleAsync(adminKullanici, "Admin");
            }
        }

        // 3. Örnek hizmetler (Veritabanı boşsa temel klinik hizmetlerini oluştur)
        if (!await context.Hizmetler.AnyAsync())
        {
            context.Hizmetler.AddRange(
                new Hizmet
                {
                    Ad = "Genel Muayene",
                    Aciklama = "Kapsamlı fiziksel sağlık kontrolü ve genel değerlendirme.",
                    SureDakika = 30,
                    Ucret = 750m
                },
                new Hizmet
                {
                    Ad = "Aşı Uygulaması",
                    Aciklama = "Kuduz, karma ve parazit aşı uygulamaları.",
                    SureDakika = 20,
                    Ucret = 500m
                },
                new Hizmet
                {
                    Ad = "Diş Temizliği",
                    Aciklama = "Ultrasonik diş taşı temizliği ve ağız bakımı.",
                    SureDakika = 45,
                    Ucret = 1200m
                },
                new Hizmet
                {
                    Ad = "Kısırlaştırma",
                    Aciklama = "Anestezi altında cerrahi kısırlaştırma operasyonu ve kontrol.",
                    SureDakika = 90,
                    Ucret = 3500m
                }
            );

            await context.SaveChangesAsync();
        }

        // 4. Örnek Veteriner hesabı (Randevu onay/red ve muayene notu testleri için)
        const string vetEmail = "veteriner@vetklinik.com";
        var vetKullanici = await userManager.FindByEmailAsync(vetEmail);
        if (vetKullanici is null)
        {
            vetKullanici = new UygulamaKullanicisi
            {
                UserName = vetEmail,
                Email = vetEmail,
                AdSoyad = "Dr. Ahmet Yılmaz",
                EmailConfirmed = true
            };

            var sonuc = await userManager.CreateAsync(vetKullanici, "sau");
            if (sonuc.Succeeded)
            {
                await userManager.AddToRoleAsync(vetKullanici, "Veteriner");
            }
        }

        // Veteriner kullanıcısını veritabanındaki bir Veteriner kaydıyla eşleştir
        if (vetKullanici is not null)
        {
            var eslesmisVet = await context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.KullaniciId == vetKullanici.Id);

            if (eslesmisVet is null)
            {
                var bosVet = await context.Veterinerler
                    .Include(v => v.Hizmetler)
                    .FirstOrDefaultAsync(v => v.KullaniciId == null);

                if (bosVet is not null)
                {
                    bosVet.KullaniciId = vetKullanici.Id;
                    eslesmisVet = bosVet;
                }
                else
                {
                    eslesmisVet = new Veteriner
                    {
                        AdSoyad = vetKullanici.AdSoyad,
                        UzmanlikAlani = "Genel Veterinerlik",
                        MesaiBaslangic = new TimeOnly(9, 0),
                        MesaiBitis = new TimeOnly(17, 0),
                        KullaniciId = vetKullanici.Id
                    };
                    context.Veterinerler.Add(eslesmisVet);
                }
            }

            if (!eslesmisVet.Hizmetler.Any())
            {
                var hizmetler = await context.Hizmetler.ToListAsync();
                foreach (var hizmet in hizmetler)
                {
                    eslesmisVet.Hizmetler.Add(hizmet);
                }
            }

            await context.SaveChangesAsync();
        }
    }
}