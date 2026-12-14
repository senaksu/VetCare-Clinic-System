using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Web.Models.Entities;

/// <summary>
/// Sistemde tanımlı veteriner kliniğini ve çalışma saatlerini temsil eder.
/// </summary>
public class Clinic
{
    /// <summary>Klinik birincil anahtarı.</summary>
    public int Id { get; set; }

    /// <summary>Kliniğin adı.</summary>
    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150, ErrorMessage = "Klinik adı en fazla 150 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Kliniğin açık adresi.</summary>
    [Required(ErrorMessage = "Adres alanı zorunludur.")]
    [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
    public string Address { get; set; } = string.Empty;

    /// <summary>Kliniğin iletişim telefonu.</summary>
    [Required(ErrorMessage = "Telefon numarası zorunludur.")]
    [StringLength(20, ErrorMessage = "Telefon numarası en fazla 20 karakter olabilir.")]
    public string Phone { get; set; } = string.Empty;

    /// <summary>Kliniğin günlük açılış saati.</summary>
    [Required]
    public TimeSpan OpeningTime { get; set; } = new TimeSpan(9, 0, 0);

    /// <summary>Kliniğin günlük kapanış saati.</summary>
    [Required]
    public TimeSpan ClosingTime { get; set; } = new TimeSpan(19, 0, 0);

    /// <summary>Kliniğin aktif olarak randevu kabul edip etmediğini belirtir.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Kliniğin sunduğu hizmetler (1-N ilişki).</summary>
    public ICollection<ClinicService> Services { get; set; } = new List<ClinicService>();

    /// <summary>Klinikte görev yapan veteriner hekimler (1-N ilişki).</summary>
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();

    /// <summary>Bu klinik için oluşturulan randevular (1-N ilişki).</summary>
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
