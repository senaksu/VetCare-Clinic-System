using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Web.Models.Entities;

/// <summary>
/// Klinikte görev yapan veteriner hekimi ve kullanıcı hesabı bağlantısını temsil eder.
/// </summary>
public class Veterinarian
{
    /// <summary>Veteriner hekim birincil anahtarı.</summary>
    public int Id { get; set; }

    /// <summary>Hekimin sistem girişine karşılık gelen Identity kullanıcı kimliği (1-1 ilişki).</summary>
    [Required]
    public string UserId { get; set; } = string.Empty;

    /// <summary>Hekimin görev yaptığı klinik kimliği.</summary>
    [Required]
    public int ClinicId { get; set; }

    /// <summary>Hekimin ünvanıyla birlikte tam adı.</summary>
    [Required(ErrorMessage = "Hekim adı soyadı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hekim adı en fazla 100 karakter olabilir.")]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Hekimin uzmanlık alanı (Küçük Hayvan, Cerrahi, Dermatoloji, Egzotik Hayvan vb.).</summary>
    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150, ErrorMessage = "Uzmanlık alanı en fazla 150 karakter olabilir.")]
    public string Specialty { get; set; } = string.Empty;

    /// <summary>Hekim hakkında kısa özgeçmiş/bilgi.</summary>
    [StringLength(1000, ErrorMessage = "Biyografi en fazla 1000 karakter olabilir.")]
    public string? Bio { get; set; }

    /// <summary>İsteğe bağlı profil fotoğrafı yolu.</summary>
    [StringLength(300)]
    public string? PhotoUrl { get; set; }

    /// <summary>Hekimin aktif olarak randevu kabul edip etmediğini belirtir.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Hekimin Identity kullanıcı hesabı (1-1).</summary>
    public ApplicationUser? User { get; set; }

    /// <summary>Görev yaptığı klinik.</summary>
    public Clinic? Clinic { get; set; }

    /// <summary>Hekimin verebildiği hizmetler (M-N ara tablo).</summary>
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

    /// <summary>Hekimin haftalık çalışma/müsaitlik saatleri (1-N).</summary>
    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();

    /// <summary>Hekimin tarih bazlı özel kapalı saat blokları / istisnaları (1-N).</summary>
    public ICollection<VeterinarianBlockedSlot> BlockedSlots { get; set; } = new List<VeterinarianBlockedSlot>();

    /// <summary>Hekime atanmış randevular (1-N).</summary>
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
