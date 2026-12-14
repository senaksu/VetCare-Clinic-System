namespace VetClinicSystem.Web.Models.DTOs;

/// <summary>
/// Admin kullanıcı listesi ve hayvan sahibi seçimi için özet DTO.
/// </summary>
public class UserSummaryDto
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];
    public int PetCount { get; set; }
    public bool HasVeterinarianProfile { get; set; }
    public DateTime CreatedAt { get; set; }
}
