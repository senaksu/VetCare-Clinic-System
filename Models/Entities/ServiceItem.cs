using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinicManagementSystem.Models.Entities
{
    public class ServiceItem
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty; // Muayene, Aşı, Kısırlaştırma vb.

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        [Range(10, 480, ErrorMessage = "Hizmet süresi 10 ile 480 dakika arasında olmalıdır.")]
        public int DurationMinutes { get; set; } // Çakışma hesabı için kritik

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 100000)]
        public decimal Price { get; set; }

        public int ClinicId { get; set; }
        public Clinic? Clinic { get; set; }

        // Navigation Properties
        public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}