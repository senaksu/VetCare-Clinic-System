using Microsoft.AspNetCore.DataProtection;

namespace VetClinicSystem.Web.Services.Interfaces;

/// <summary>
/// Kullanıcıya özel, süre sınırlı ve imzalı MCP erişim token'ları üretir ve doğrular.
/// </summary>
public interface IMcpTokenService
{
    string GenerateToken(string userId, TimeSpan? lifetime = null);
    string? ValidateToken(string token);
}
