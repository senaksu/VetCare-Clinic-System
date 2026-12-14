using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetClinicSystem.Web.Models.Entities;

/// <summary>
/// ASP.NET Core Identity tabanlı sistem kullanıcısını temsil eder (Admin, Veteriner veya Uye).
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>Kullanıcının tam adı soyadı.</summary>
    [Required(ErrorMessage = "Ad soyad alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Hesabın oluşturulma tarihi (UTC).</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Üye rolündeki kullanıcının sahip olduğu evcil hayvanlar (1-N ilişki).</summary>
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();

    /// <summary>Veteriner rolündeki kullanıcının hekim profili (1-1 opsiyonel ilişki).</summary>
    public Veterinarian? VeterinarianProfile { get; set; }
}
