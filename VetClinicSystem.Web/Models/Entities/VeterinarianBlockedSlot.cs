using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Web.Models.Entities;

/// <summary>
/// Veteriner hekimin tüm günü kapatmadan yalnızca belirli bir tarihte ve saat aralığında
/// randevuya kapalı olduğu özel mola/izin/operasyon bloğunu temsil eder.
/// </summary>
public class VeterinarianBlockedSlot
{
    /// <summary>İstisna bloğu birincil anahtarı.</summary>
    public int Id { get; set; }

    /// <summary>İlgili veteriner hekim kimliği.</summary>
    [Required]
    public int VeterinarianId { get; set; }

    /// <summary>Bloklamanın yalnızca geçerli olduğu tarih (gün bazında saklanır).</summary>
    [Required]
    [DataType(DataType.Date)]
    public DateTime BlockedDate { get; set; }

    /// <summary>Kapalı aralığın başlangıç saati.</summary>
    [Required]
    public TimeSpan StartTime { get; set; }

    /// <summary>Kapalı aralığın bitiş saati.</summary>
    [Required]
    public TimeSpan EndTime { get; set; }

    /// <summary>İsteğe bağlı bloklama nedeni (ör. Klinik içi operasyon, seminer, kısa izin).</summary>
    [StringLength(200)]
    public string? Reason { get; set; }

    /// <summary>Kaydın oluşturulma zamanı (UTC).</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Bağlı olduğu veteriner hekim.</summary>
    public Veterinarian? Veterinarian { get; set; }
}
