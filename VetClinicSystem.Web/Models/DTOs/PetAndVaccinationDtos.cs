using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Web.Models.DTOs;

/// <summary>
/// Evcil hayvan özet ve detay DTO'su.
/// </summary>
public class PetDto
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }
    public decimal WeightKg { get; set; }
    public string? PhotoUrl { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Evcil hayvan oluşturma ve güncelleme istek DTO'su.
/// </summary>
public class PetSaveDto
{
    public int Id { get; set; }

    /// <summary>Admin tarafından başka bir üye adına kayıt açılırken doldurulur; Üye rolünde yoksayılır.</summary>
    public string? OwnerId { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür alanı zorunludur.")]
    [StringLength(50)]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk alanı zorunludur.")]
    [StringLength(80)]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    public DateTime BirthDate { get; set; }

    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [Range(0.05, 200, ErrorMessage = "Kilo 0.05 kg ile 200 kg arasında olmalıdır.")]
    public decimal WeightKg { get; set; }

    [StringLength(300)]
    public string? PhotoUrl { get; set; }
}

/// <summary>
/// Aşı kaydının zaman durumunu belirtir.
/// </summary>
public enum VaccinationDueStatus
{
    Yapildi = 0,
    Yaklasiyor = 1,
    Gecikti = 2
}

/// <summary>
/// Aşı kaydı ve yaklaşan/gecikmiş doz bilgisini taşıyan DTO.
/// </summary>
public class VaccinationRecordDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public int? VeterinarianId { get; set; }
    public string? VeterinarianName { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public DateTime AdministeredDate { get; set; }
    public DateTime? NextDueDate { get; set; }
    public string? Notes { get; set; }
    public VaccinationDueStatus DueStatus { get; set; }
    public string DueStatusLabel => DueStatus switch
    {
        VaccinationDueStatus.Gecikti => "Gecikti",
        VaccinationDueStatus.Yaklasiyor => "Yaklaşıyor",
        _ => NextDueDate.HasValue ? "Güncel" : "Yapıldı"
    };
    public string DueRelativeText { get; set; } = string.Empty;
}

/// <summary>
/// Aşı kaydı oluşturma ve güncelleme DTO'su.
/// </summary>
public class VaccinationSaveDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    public int PetId { get; set; }

    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120)]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    public DateTime AdministeredDate { get; set; } = DateTime.Today;

    public DateTime? NextDueDate { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
