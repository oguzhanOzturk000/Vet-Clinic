using Microsoft.AspNetCore.Identity;
using Vet_Clinic.Models;
using Vet_Clinic.Services;
using Microsoft.EntityFrameworkCore;
using Vet_Clinic.Data;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(o =>
{
    var m = o.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Bu alan boş bırakılamaz.");
    m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}', {alan} için geçerli bir değer değil.");
    m.SetValueMustBeANumberAccessor(alan => $"{alan} bir sayı olmalıdır.");
});

// PostgreSQL bağlantısı ile AppDbContext kaydı (Scoped yaşam döngüsüyle)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();

// ASP.NET Core Identity ve Rol servisleri
builder.Services.AddIdentity<UygulamaKullanicisi, IdentityRole>(options =>
{
    // Ödevde istenen Admin parolası ("sau") kabul edilebilsin diye parola kurallarını esnetiyoruz
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 3;

    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// Giriş ve yetkisiz erişim yönlendirme adresleri
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimReddedildi";
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication(); // ← Kim olduğunu belirle (UseAuthorization'dan ÖNCE)
app.UseAuthorization();  // ← Yetkisi var mı bak

app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

await SeedData.BaslatAsync(app.Services);

app.Run();