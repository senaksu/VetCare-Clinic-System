using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Web.Models.Entities;

/// <summary>
/// Bir randevu sürecinde ilgili veteriner hekim tarafından girilen muayene bulgusu ve tedavi notunu temsil eder.
/// </summary>
public class ExaminationNote
{
    /// <summary>Muayene notu birincil anahtarı.</summary>
    public int Id { get; set; }

    /// <summary>Bağlı olduğu randevu kimliği (1-1 benzersiz ilişki).</summary>
    [Required]
    public int AppointmentId { get; set; }

    /// <summary>Muayene notunu giren veteriner hekim kimliği.</summary>
    [Required]
    public int VeterinarianId { get; set; }

    /// <summary>Klinik teşhis veya muayene özeti.</summary>
    [Required(ErrorMessage = "Teşhis/bulgu alanı zorunludur.")]
    [StringLength(300, ErrorMessage = "Teşhis en fazla 300 karakter olabilir.")]
    public string Diagnosis { get; set; } = string.Empty;

    /// <summary>Uygulanan tedavi, reçete ve takip önerileri.</summary>
    [Required(ErrorMessage = "Muayene notu alanı zorunludur.")]
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    public string TreatmentNotes { get; set; } = string.Empty;

    /// <summary>Notun oluşturulma tarihi (UTC).</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Notun son güncellenme tarihi (UTC).</summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>İlişkili randevu (1-1).</summary>
    public Appointment? Appointment { get; set; }

    /// <summary>Notu oluşturan veteriner hekim.</summary>
    public Veterinarian? Veterinarian { get; set; }
}
