using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using VetClinicSystem.Web.Models.Enums;

namespace VetClinicSystem.Web.Models.Entities;

/// <summary>
/// Evcil hayvan, hizmet, veteriner hekim ve zaman aralığını içeren randevu kaydını temsil eder.
/// Oluşturma anındaki hizmet süresi ve ücreti snapshot olarak saklanır; gelecekteki fiyat/süre
/// değişiklikleri geçmiş randevuları ve ciro raporlarını bozmaz.
/// </summary>
public class Appointment
{
    /// <summary>Randevu birincil anahtarı.</summary>
    public int Id { get; set; }

    /// <summary>Randevunun alındığı klinik kimliği.</summary>
    [Required]
    public int ClinicId { get; set; }

    /// <summary>Randevu alınan evcil hayvan kimliği.</summary>
    [Required]
    public int PetId { get; set; }

    /// <summary>Randevuyu gerçekleştirecek veteriner hekim kimliği.</summary>
    [Required]
    public int VeterinarianId { get; set; }

    /// <summary>Seçilen klinik hizmeti kimliği.</summary>
    [Required]
    public int ClinicServiceId { get; set; }

    /// <summary>Randevu tarihi (yalnızca gün bazında kullanılır).</summary>
    [Required]
    [DataType(DataType.Date)]
    public DateTime AppointmentDate { get; set; }

    /// <summary>Randevu başlangıç saati.</summary>
    [Required]
    public TimeSpan StartTime { get; set; }

    /// <summary>Randevu bitiş saati (StartTime + DurationMinutesSnapshot).</summary>
    [Required]
    public TimeSpan EndTime { get; set; }

    /// <summary>Randevu oluşturulduğu andaki hizmet süresi (dakika).</summary>
    [Required]
    public int DurationMinutesSnapshot { get; set; }

    /// <summary>Randevu oluşturulduğu andaki hizmet ücreti (ciro bütünlüğü için sabitlenir).</summary>
    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal PriceSnapshot { get; set; }

    /// <summary>Randevu onay ve süreç durumu (başlangıçta Bekliyor).</summary>
    [Required]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;

    /// <summary>Hayvan sahibinin randevu talebi sırasında ilettiği ön not.</summary>
    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    public string? Notes { get; set; }

    /// <summary>Randevu kaydının oluşturulma zamanı (UTC).</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Randevunun bağlı olduğu klinik.</summary>
    public Clinic? Clinic { get; set; }

    /// <summary>Randevu alınan evcil hayvan.</summary>
    public Pet? Pet { get; set; }

    /// <summary>Randevuya atanan veteriner hekim.</summary>
    public Veterinarian? Veterinarian { get; set; }

    /// <summary>Randevuda sunulan hizmet.</summary>
    public ClinicService? ClinicService { get; set; }

    /// <summary>Randevu için hekim tarafından girilen muayene notu (1-1 ilişki).</summary>
    public ExaminationNote? ExaminationNote { get; set; }
}
