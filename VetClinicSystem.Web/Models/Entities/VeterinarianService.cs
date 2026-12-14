namespace VetClinicSystem.Web.Models.Entities;

/// <summary>
/// Veteriner hekimler ile verebildikleri klinik hizmetleri arasındaki çoka-çok (M-N) ilişkiyi temsil eder.
/// </summary>
public class VeterinarianService
{
    /// <summary>Veteriner hekim kimliği (bileşik anahtar parçası).</summary>
    public int VeterinarianId { get; set; }

    /// <summary>Klinik hizmeti kimliği (bileşik anahtar parçası).</summary>
    public int ClinicServiceId { get; set; }

    /// <summary>İlişkili veteriner hekim.</summary>
    public Veterinarian? Veterinarian { get; set; }

    /// <summary>İlişkili klinik hizmeti.</summary>
    public ClinicService? ClinicService { get; set; }
}
