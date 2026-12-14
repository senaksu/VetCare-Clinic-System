using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Web.Models.DTOs;

/// <summary>
/// Veteriner hekim özet ve detay bilgilerini taşıyan DTO.
/// </summary>
public class VeterinarianDto
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? PhotoUrl { get; set; }
    public bool IsActive { get; set; }
    public List<ClinicServiceDto> OfferedServices { get; set; } = [];
    public List<VeterinarianAvailabilityDto> Availabilities { get; set; } = [];
    public List<VeterinarianBlockedSlotDto> BlockedSlots { get; set; } = [];
}

/// <summary>
/// Veteriner hekim oluşturma isteği (Identity hesabı + hekim profili + hizmet yetkileri).
/// </summary>
public class VeterinarianCreateDto
{
    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Başlangıç şifresi zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    public string Specialty { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Bio { get; set; }

    [StringLength(300)]
    public string? PhotoUrl { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Hekimin sunabileceği hizmet kimlikleri.</summary>
    public List<int> ServiceIds { get; set; } = [];
}

/// <summary>
/// Veteriner hekim güncelleme isteği.
/// </summary>
public class VeterinarianUpdateDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    public string Specialty { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Bio { get; set; }

    [StringLength(300)]
    public string? PhotoUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public List<int> ServiceIds { get; set; } = [];
}

/// <summary>
/// Hekimin haftalık çalışma/müsaitlik ve isteğe bağlı rutin öğle arası saatini temsil eden DTO.
/// </summary>
public class VeterinarianAvailabilityDto
{
    public int Id { get; set; }
    public int VeterinarianId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public TimeSpan? BreakStartTime { get; set; }
    public TimeSpan? BreakEndTime { get; set; }
    public bool IsAvailable { get; set; } = true;
}

/// <summary>
/// Hekimin belirli bir tarihte ve saat aralığında kapalı olduğu istisna bloğu DTO'su.
/// </summary>
public class VeterinarianBlockedSlotDto
{
    public int Id { get; set; }
    public int VeterinarianId { get; set; }
    public DateTime BlockedDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string? Reason { get; set; }
}

/// <summary>
/// Tarih bazlı yeni saatlik izin/mola bloğu oluşturma isteği.
/// </summary>
public class VeterinarianBlockedSlotCreateDto
{
    [Required]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Tarih seçimi zorunludur.")]
    public DateTime BlockedDate { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    public TimeSpan StartTime { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    public TimeSpan EndTime { get; set; }

    [StringLength(200)]
    public string? Reason { get; set; }
}

/// <summary>
/// Belirli bir tarih ve hizmet için uygun hekim, tüm gün slotları (dolu/öğle arası/taşma nedenleriyle) ve müsait saat dilimlerini döndüren DTO.
/// </summary>
public class AvailableVeterinarianSlotsDto
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public int ServiceDurationMinutes { get; set; }
    public decimal ServicePrice { get; set; }
    public string WorkingHoursSummary { get; set; } = string.Empty;
    public List<TimeSlotDto> AvailableSlots { get; set; } = [];
    public List<TimeSlotDto> AllSlots { get; set; } = [];
}

/// <summary>
/// Tek bir randevu başlangıç-bitiş saat dilimi ve müsaitlik/kısıt durumu.
/// </summary>
public class TimeSlotDto
{
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string DisplayText => $"{StartTime:hh\\:mm} - {EndTime:hh\\:mm}";
    public bool IsAvailable { get; set; } = true;
    public string StatusCode { get; set; } = "Available";
    public string StatusLabel { get; set; } = "Müsait";
    public string? UnavailableReason { get; set; }
}
