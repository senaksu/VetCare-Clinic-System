using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Web.Models.Entities;

/// <summary>
/// Bir evcil hayvanın geçmiş veya planlanmış aşı doz kaydını temsil eder.
/// </summary>
public class VaccinationRecord
{
    /// <summary>Aşı kaydı birincil anahtarı.</summary>
    public int Id { get; set; }

    /// <summary>Aşının uygulandığı evcil hayvan kimliği.</summary>
    [Required]
    public int PetId { get; set; }

    /// <summary>Aşıyı uygulayan veteriner hekim kimliği (dış klinik geçmiş kayıtları için boş olabilir).</summary>
    public int? VeterinarianId { get; set; }

    /// <summary>Uygulanan aşının adı (Kuduz, Karma, Lösemi vb.).</summary>
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120, ErrorMessage = "Aşı adı en fazla 120 karakter olabilir.")]
    public string VaccineName { get; set; } = string.Empty;

    /// <summary>Aşının uygulandığı tarih.</summary>
    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    [DataType(DataType.Date)]
    public DateTime AdministeredDate { get; set; }

    /// <summary>Bir sonraki doz için planlanan hatırlatma tarihi.</summary>
    [DataType(DataType.Date)]
    public DateTime? NextDueDate { get; set; }

    /// <summary>Aşı ile ilgili isteğe bağlı ek notlar (parti no, reaksiyon vb.).</summary>
    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    public string? Notes { get; set; }

    /// <summary>İlgili evcil hayvan.</summary>
    public Pet? Pet { get; set; }

    /// <summary>Aşıyı uygulayan veteriner hekim.</summary>
    public Veterinarian? Veterinarian { get; set; }
}
