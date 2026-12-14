using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;

namespace VetClinicSystem.Web.Models.ViewModels;

/// <summary>
/// Evcil hayvan oluşturma/güncelleme formu (isteğe bağlı fotoğraf yükleme dahil).
/// </summary>
public class PetFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Hayvan Sahibi")]
    public string? OwnerId { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür alanı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür (Kedi, Köpek, Kuş vb.)")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk alanı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Irk")]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime BirthDate { get; set; } = DateTime.Today.AddYears(-1);

    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [Range(0.05, 200, ErrorMessage = "Kilo 0.05 kg ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal WeightKg { get; set; } = 4.0m;

    public string? ExistingPhotoUrl { get; set; }

    [Display(Name = "Fotoğraf (İsteğe Bağlı)")]
    public IFormFile? PhotoFile { get; set; }

    public List<SelectListItem> OwnerOptions { get; set; } = [];
}

/// <summary>
/// Evcil hayvan detay sayfası ViewModel'i.
/// </summary>
public class PetDetailsViewModel
{
    public PetDto Pet { get; set; } = new();
    public List<VaccinationRecordDto> Vaccinations { get; set; } = [];
    public List<AppointmentDto> Appointments { get; set; } = [];
    public List<ExaminationNoteDto> ExaminationNotes { get; set; } = [];
}

/// <summary>
/// Randevu oluşturma ViewModel'i.
/// </summary>
public class AppointmentCreateViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int ClinicServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateTime AppointmentDate { get; set; } = DateTime.Today.AddDays(1);

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Saat")]
    public TimeSpan StartTime { get; set; }

    [StringLength(500)]
    [Display(Name = "Şikayet / Ön Not (İsteğe Bağlı)")]
    public string? Notes { get; set; }

    public List<SelectListItem> PetOptions { get; set; } = [];
    public List<ClinicServiceDto> ServiceOptions { get; set; } = [];
    public List<AvailableVeterinarianSlotsDto> AvailableVeterinarians { get; set; } = [];
}

/// <summary>
/// Randevu listesi ve filtreleme ViewModel'i.
/// </summary>
public class AppointmentIndexViewModel
{
    public AppointmentFilterDto Filter { get; set; } = new();
    public List<AppointmentDto> Appointments { get; set; } = [];
    public List<SelectListItem> ClinicOptions { get; set; } = [];
    public List<SelectListItem> VeterinarianOptions { get; set; } = [];
    public List<SelectListItem> ServiceOptions { get; set; } = [];
}

/// <summary>
/// Giriş yapmamış ziyaretçiler için Ana Sayfa gerçek veritabanı vitrin modeli.
/// </summary>
public class HomeShowcaseViewModel
{
    public List<ClinicDto> ActiveClinics { get; set; } = [];
    public List<ClinicServiceDto> ActiveServices { get; set; } = [];
    public List<VeterinarianDto> ActiveVeterinarians { get; set; } = [];
}

/// <summary>
/// Hekim haftalık müsaitlik, öğle arası ve tarih bazlı saat bloklama düzenleme ViewModel'i.
/// </summary>
public class VeterinarianAvailabilityFormViewModel
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public string ClinicHoursInfo { get; set; } = string.Empty;
    public bool IsAdminContext { get; set; }
    public List<AvailabilityDayRowViewModel> Days { get; set; } = [];
    public List<VeterinarianBlockedSlotDto> BlockedSlots { get; set; } = [];
    public DateTime NewBlockedDate { get; set; } = DateTime.Today.AddDays(1);
    public TimeSpan NewBlockStartTime { get; set; } = new TimeSpan(14, 0, 0);
    public TimeSpan NewBlockEndTime { get; set; } = new TimeSpan(16, 0, 0);
    public string? NewBlockReason { get; set; }
}

/// <summary>
/// Haftanın tek bir günü için çalışma saati ve isteğe bağlı rutin öğle arası satırı.
/// </summary>
public class AvailabilityDayRowViewModel
{
    public DayOfWeek DayOfWeek { get; set; }
    public string DayLabel { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public TimeSpan StartTime { get; set; } = new TimeSpan(9, 0, 0);
    public TimeSpan EndTime { get; set; } = new TimeSpan(17, 0, 0);
    public TimeSpan? BreakStartTime { get; set; }
    public TimeSpan? BreakEndTime { get; set; }
}

/// <summary>
/// Aşı kaydı oluşturma/düzenleme ViewModel'i.
/// </summary>
public class VaccinationFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Display(Name = "Uygulayan Hekim")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateTime AdministeredDate { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    [Display(Name = "Bir Sonraki Doz Tarihi")]
    public DateTime? NextDueDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    public List<SelectListItem> PetOptions { get; set; } = [];
    public List<SelectListItem> VeterinarianOptions { get; set; } = [];
}

/// <summary>
/// Veteriner hekim oluşturma/düzenleme form seçeneklerini taşır.
/// </summary>
public class VeterinarianFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Başlangıç Şifresi")]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Uzmanlık Alanı")]
    public string Specialty { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Özgeçmiş")]
    public string? Bio { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = [];

    public List<SelectListItem> ClinicOptions { get; set; } = [];
    public List<ClinicServiceDto> AllServices { get; set; } = [];
}
