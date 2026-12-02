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

        // 3. Örnek Veteriner hesabı (Randevu onay/red ve muayene notu testleri için)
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
                .FirstOrDefaultAsync(v => v.KullaniciId == vetKullanici.Id);

            if (eslesmisVet is null)
            {
                var bosVet = await context.Veterinerler
                    .FirstOrDefaultAsync(v => v.KullaniciId == null);

                if (bosVet is not null)
                {
                    bosVet.KullaniciId = vetKullanici.Id;
                }
                else
                {
                    context.Veterinerler.Add(new Veteriner
                    {
                        AdSoyad = vetKullanici.AdSoyad,
                        UzmanlikAlani = "Genel Veterinerlik",
                        MesaiBaslangic = new TimeOnly(9, 0),
                        MesaiBitis = new TimeOnly(17, 0),
                        KullaniciId = vetKullanici.Id
                    });
                }

                await context.SaveChangesAsync();
            }
        }
    }
}