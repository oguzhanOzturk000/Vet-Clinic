using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Vet_Clinic.Models;

namespace Vet_Clinic.Security;

public class McpBearerHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "McpBearer";
    public const string TokenAmaci = "VetClinic.McpBearerToken.v1";

    private readonly IDataProtectionProvider _dataProtectionProvider;

    public McpBearerHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IDataProtectionProvider dataProtectionProvider)
        : base(options, logger, encoder)
    {
        _dataProtectionProvider = dataProtectionProvider;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var headerDegeri))
        {
            return AuthenticateResult.NoResult();
        }

        var baslik = headerDegeri.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var token = baslik["Bearer ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            return AuthenticateResult.Fail("Token boş.");
        }

        string userId;
        try
        {
            var protector = _dataProtectionProvider
                .CreateProtector(TokenAmaci)
                .ToTimeLimitedDataProtector();

            userId = protector.Unprotect(token);
        }
        catch
        {
            return AuthenticateResult.Fail("Geçersiz veya süresi dolmuş token.");
        }

        var userManager = Context.RequestServices.GetRequiredService<UserManager<UygulamaKullanicisi>>();
        var kullanici = await userManager.FindByIdAsync(userId);
        if (kullanici is null)
        {
            return AuthenticateResult.Fail("Kullanıcı bulunamadı.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),
            new(ClaimTypes.Name, kullanici.UserName ?? kullanici.Email ?? string.Empty),
            new(ClaimTypes.Email, kullanici.Email ?? string.Empty)
        };

        var roller = await userManager.GetRolesAsync(kullanici);
        foreach (var rol in roller)
        {
            claims.Add(new Claim(ClaimTypes.Role, rol));
        }

        var kimlik = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(kimlik);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return AuthenticateResult.Success(ticket);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}