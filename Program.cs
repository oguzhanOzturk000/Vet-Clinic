using Microsoft.AspNetCore.Authentication;
using Vet_Clinic.Security;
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

builder.Services.AddSingleton<IKlinikAyarServisi, KlinikAyarServisi>();
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IKlinikRaporServisi, KlinikRaporServisi>();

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

    // /api/ ile başlayan isteklerde giriş sayfasına yönlendirmek yerine 401/403 dön
    options.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddHttpContextAccessor();

builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpBearerHandler>(McpBearerHandler.SchemeName, null);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpYetki", policy =>
    {
        policy.AddAuthenticationSchemes(IdentityConstants.ApplicationScheme, McpBearerHandler.SchemeName);
        policy.RequireAuthenticatedUser();
    });
});

// MCP Sunucusu (Streamable HTTP + Assembly içindeki tüm [McpServerToolType] araçları)
builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

builder.Services.AddHttpClient();
builder.Services.AddScoped<IKlinikAsistanServisi, KlinikAsistanServisi>();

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

app.UseAuthentication(); // UseRouting'den SONRA
app.UseAuthorization();  // UseAuthentication'dan SONRA

app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP uç noktası (Yalnızca giriş yapmış Cookie veya Bearer token sahipleri erişebilir)
app.MapMcp("/mcp").RequireAuthorization("McpYetki");

await SeedData.BaslatAsync(app.Services);

app.Run();