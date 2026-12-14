using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinicSystem.Web.Models.Entities;

/// <summary>
/// Hayvan sahibine (Uye) ait evcil hayvan hasta kaydını temsil eder.
/// </summary>
public class Pet
{
    /// <summary>Evcil hayvan birincil anahtarı.</summary>
    public int Id { get; set; }

    /// <summary>Hayvan sahibinin (ApplicationUser) kimliği.</summary>
    [Required]
    public string OwnerId { get; set; } = string.Empty;

    /// <summary>Evcil hayvanın adı.</summary>
    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Hayvan adı en fazla 80 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Hayvan türü (Kedi, Köpek, Kuş, Tavşan vb.).</summary>
    [Required(ErrorMessage = "Tür alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    public string Species { get; set; } = string.Empty;

    /// <summary>Hayvan ırkı.</summary>
    [Required(ErrorMessage = "Irk alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    public string Breed { get; set; } = string.Empty;

    /// <summary>Doğum tarihi.</summary>
    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    public DateTime BirthDate { get; set; }

    /// <summary>Kilogram cinsinden güncel ağırlığı.</summary>
    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [Range(0.05, 200, ErrorMessage = "Kilo 0.05 kg ile 200 kg arasında olmalıdır.")]
    [Column(TypeName = "decimal(5,2)")]
    public decimal WeightKg { get; set; }

    /// <summary>İsteğe bağlı yüklenmiş fotoğraf yolu.</summary>
    [StringLength(300)]
    public string? PhotoUrl { get; set; }

    /// <summary>Kayıt oluşturulma tarihi (UTC).</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Hayvan sahibi kullanıcı.</summary>
    public ApplicationUser? Owner { get; set; }

    /// <summary>Hayvana ait aşı kayıtları (1-N).</summary>
    public ICollection<VaccinationRecord> Vaccinations { get; set; } = new List<VaccinationRecord>();

    /// <summary>Hayvan adına alınmış randevular (1-N).</summary>
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
