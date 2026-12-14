using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Web.Models.DTOs;

/// <summary>
/// Klinik listeleme ve detay görünümleri için kullanılan DTO.
/// </summary>
public class ClinicDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public TimeSpan OpeningTime { get; set; }
    public TimeSpan ClosingTime { get; set; }
    public bool IsActive { get; set; }
    public int ServiceCount { get; set; }
    public int VeterinarianCount { get; set; }
}

/// <summary>
/// Klinik oluşturma ve güncelleme istek DTO'su.
/// </summary>
public class ClinicSaveDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres alanı zorunludur.")]
    [StringLength(300)]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    public TimeSpan OpeningTime { get; set; } = new TimeSpan(9, 0, 0);

    [Required]
    public TimeSpan ClosingTime { get; set; } = new TimeSpan(19, 0, 0);

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Klinik hizmeti listeleme ve detay DTO'su.
/// </summary>
public class ClinicServiceDto
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; }
}

/// <summary>
/// Klinik hizmeti oluşturma ve güncelleme istek DTO'su.
/// </summary>
public class ClinicServiceSaveDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required]
    [Range(5, 480, ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
    public int DurationMinutes { get; set; }

    [Required]
    [Range(0, 1000000, ErrorMessage = "Ücret 0 veya daha büyük olmalıdır.")]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;
}
