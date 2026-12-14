using System.ComponentModel.DataAnnotations;
using VetClinicSystem.Web.Models.Enums;

namespace VetClinicSystem.Web.Models.DTOs;

/// <summary>
/// Randevu oluşturma, listeleme ve detay görünümleri için kullanılan DTO.
/// </summary>
public class AppointmentDto
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string PetSpecies { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public int ClinicServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public DateTime AppointmentDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public AppointmentStatus Status { get; set; }
    public string StatusLabel => Status switch
    {
        AppointmentStatus.Bekliyor => "Bekliyor",
        AppointmentStatus.Onaylandi => "Onaylandı",
        AppointmentStatus.Reddedildi => "Reddedildi",
        AppointmentStatus.Tamamlandi => "Tamamlandı",
        AppointmentStatus.IptalEdildi => "İptal Edildi",
        _ => Status.ToString()
    };
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public ExaminationNoteDto? ExaminationNote { get; set; }
}

/// <summary>
/// Yeni randevu talebi DTO'su.
/// </summary>
public class AppointmentCreateDto
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    public int ClinicServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    public DateTime AppointmentDate { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    public TimeSpan StartTime { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

/// <summary>
/// Randevu oluşturma sonucunu ve çakışma durumunda alternatif müsait saatleri döner.
/// </summary>
public class AppointmentCreateResultDto
{
    public AppointmentDto? Appointment { get; set; }
    public List<TimeSlotDto> SuggestedSlots { get; set; } = [];
}

/// <summary>
/// Randevu listeleme ve raporlama filtre parametreleri.
/// </summary>
public class AppointmentFilterDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? ClinicId { get; set; }
    public int? VeterinarianId { get; set; }
    public int? ClinicServiceId { get; set; }
    public AppointmentStatus? Status { get; set; }
    public string? SearchTerm { get; set; }
}

/// <summary>
/// Muayene notu detay DTO'su.
/// </summary>
public class ExaminationNoteDto
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public DateTime AppointmentDate { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string TreatmentNotes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Muayene notu kaydetme/güncelleme istek DTO'su.
/// </summary>
public class ExaminationNoteSaveDto
{
    [Required]
    public int AppointmentId { get; set; }

    [Required(ErrorMessage = "Teşhis/bulgu alanı zorunludur.")]
    [StringLength(300)]
    public string Diagnosis { get; set; } = string.Empty;

    [Required(ErrorMessage = "Muayene notu alanı zorunludur.")]
    [StringLength(2000)]
    public string TreatmentNotes { get; set; } = string.Empty;
}
