using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Web.Models.Entities;

/// <summary>
/// Bir veteriner hekimin haftanın belirli bir günündeki çalışma/müsaitlik zaman aralığını temsil eder.
/// </summary>
public class VeterinarianAvailability
{
    /// <summary>Müsaitlik kaydı birincil anahtarı.</summary>
    public int Id { get; set; }

    /// <summary>İlgili veteriner hekim kimliği.</summary>
    [Required]
    public int VeterinarianId { get; set; }

    /// <summary>Haftanın günü (Pazartesi..Pazar).</summary>
    [Required]
    public DayOfWeek DayOfWeek { get; set; }

    /// <summary>Mesai başlangıç saati.</summary>
    [Required]
    public TimeSpan StartTime { get; set; }

    /// <summary>Mesai bitiş saati.</summary>
    [Required]
    public TimeSpan EndTime { get; set; }

    /// <summary>İsteğe bağlı rutin öğle arası başlangıç saati.</summary>
    public TimeSpan? BreakStartTime { get; set; }

    /// <summary>İsteğe bağlı rutin öğle arası bitiş saati.</summary>
    public TimeSpan? BreakEndTime { get; set; }

    /// <summary>İlgili günde randevuya açık olup olmadığını belirtir.</summary>
    public bool IsAvailable { get; set; } = true;

    /// <summary>Bağlı olduğu veteriner hekim.</summary>
    public Veterinarian? Veterinarian { get; set; }
}
