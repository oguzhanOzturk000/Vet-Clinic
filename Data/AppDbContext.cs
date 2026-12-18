using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Models;

namespace Vet_Clinic.Data;

public class AppDbContext : IdentityDbContext<UygulamaKullanicisi>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Ondalıklı (decimal) alanların veritabanı hassasiyetleri
        modelBuilder.Entity<Hizmet>()
            .Property(h => h.Ucret)
            .HasPrecision(10, 2);

        modelBuilder.Entity<Randevu>()
            .Property(r => r.Ucret)
            .HasPrecision(10, 2);

        modelBuilder.Entity<EvcilHayvan>()
            .Property(e => e.Kilo)
            .HasPrecision(5, 2);

        // Silme davranışları: Bir veteriner veya hizmet silinmeye çalışıldığında
        // geçmiş randevuların yanlışlıkla uçmasını engelliyoruz (Restrict)
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany(h => h.Randevular)
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Evcil hayvan silinirse tamamlanan/iptal edilen randevular korunur (SetNull),
        // aşı kayıtları hayvanla birlikte silinir (Cascade)
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(e => e.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan)
            .WithMany(e => e.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}