using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinicManagementSystem.Models.Entities
{
    public enum AppointmentStatus
    {
        Pending = 0,    // Bekliyor
        Approved = 1,   // Onaylandı
        Rejected = 2,   // Reddedildi
        Completed = 3   // Tamamlandı
    }

    public class Appointment
    {
        public int Id { get; set; }

        [Required]
        public DateTime AppointmentDateTime { get; set; }

        public int DurationMinutes { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }

        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

        [StringLength(1000)]
        public string? ExaminationNotes { get; set; } // Hekim muayene notu

        public int PetId { get; set; }
        public Pet? Pet { get; set; }

        public int VeterinarianId { get; set; }
        public Veterinarian? Veterinarian { get; set; }

        public int ServiceItemId { get; set; }
        public ServiceItem? ServiceItem { get; set; }
    }
}