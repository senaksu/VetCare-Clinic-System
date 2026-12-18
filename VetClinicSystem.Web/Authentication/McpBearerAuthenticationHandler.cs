using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetClinicSystem.Web.Models.Entities;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Authentication;

/// <summary>
/// /mcp uç noktasına gelen 'Authorization: Bearer &lt;token&gt;' isteklerini doğrulayıp
/// ilgili kullanıcının Identity ClaimsPrincipal bilgisini oluşturur.
/// </summary>
public class McpBearerAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "McpBearer";

    private readonly IMcpTokenService _mcpTokenService;
    private readonly UserManager<ApplicationUser> _userManager;

    public McpBearerAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IMcpTokenService mcpTokenService,
        UserManager<ApplicationUser> userManager)
        : base(options, logger, encoder)
    {
        _mcpTokenService = mcpTokenService;
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            return AuthenticateResult.NoResult();
        }

        var headerValue = authHeader.ToString().Trim();
        var token = headerValue.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? headerValue["Bearer ".Length..].Trim()
            : headerValue;

        var userId = _mcpTokenService.ValidateToken(token);
        if (string.IsNullOrEmpty(userId))
        {
            return AuthenticateResult.Fail("Geçersiz veya süresi dolmuş MCP erişim token'ı.");
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return AuthenticateResult.Fail("Token ile eşleşen kullanıcı bulunamadı.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.Email ?? user.UserName ?? user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty)
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return AuthenticateResult.Success(ticket);
    }
}
