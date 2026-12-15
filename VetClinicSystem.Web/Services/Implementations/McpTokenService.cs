using Microsoft.AspNetCore.DataProtection;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Services.Implementations;

/// <summary>
/// ASP.NET Core DataProtection ITimeLimitedDataProtector kullanarak
/// repoya gizli anahtar gömmeden kullanıcıya bağlı MCP erişim token'ı üretir ve doğrular.
/// </summary>
public class McpTokenService : IMcpTokenService
{
    private readonly ITimeLimitedDataProtector _protector;

    public McpTokenService(IDataProtectionProvider dataProtectionProvider)
    {
        _protector = dataProtectionProvider
            .CreateProtector("VetClinicSystem.McpAccessToken.v1")
            .ToTimeLimitedDataProtector();
    }

    public string GenerateToken(string userId, TimeSpan? lifetime = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("Token üretimi için userId boş olamaz.", nameof(userId));
        }

        return _protector.Protect(userId, lifetime ?? TimeSpan.FromDays(30));
    }

    public string? ValidateToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        try
        {
            return _protector.Unprotect(token);
        }
        catch
        {
            return null;
        }
    }
}
