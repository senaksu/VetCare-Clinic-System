using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinicSystem.Web.Models.Entities;

/// <summary>
/// Bir klinikte sunulan veterinerlik hizmetini (süre ve ücret bilgisiyle) temsil eder.
/// </summary>
public class ClinicService
{
    /// <summary>Hizmet birincil anahtarı.</summary>
    public int Id { get; set; }

    /// <summary>Hizmetin bağlı olduğu klinik kimliği.</summary>
    [Required]
    public int ClinicId { get; set; }

    /// <summary>Hizmetin adı (Muayene, Aşı, Kısırlaştırma, Diş Temizliği vb.).</summary>
    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Hizmet kapsamına dair isteğe bağlı açıklama.</summary>
    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    public string? Description { get; set; }

    /// <summary>Hizmetin dakika cinsinden tahmini süresi (çakışma motoru bu süreyi kullanır).</summary>
    [Required(ErrorMessage = "Hizmet süresi zorunludur.")]
    [Range(5, 480, ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
    public int DurationMinutes { get; set; }

    /// <summary>Hizmetin güncel ücreti.</summary>
    [Required(ErrorMessage = "Hizmet ücreti zorunludur.")]
    [Range(0, 1000000, ErrorMessage = "Ücret 0 veya daha büyük olmalıdır.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    /// <summary>Hizmetin randevu seçimine açık olup olmadığını belirtir.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Bağlı olduğu klinik.</summary>
    public Clinic? Clinic { get; set; }

    /// <summary>Bu hizmeti verebilen hekimlerle çoka-çok bağlantı koleksiyonu.</summary>
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();

    /// <summary>Bu hizmet için alınan randevular.</summary>
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
