using System.ComponentModel.DataAnnotations;

namespace VetClinicManagementSystem.Models.Entities
{
    public class Veterinarian
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(150)]
        public string Specialization { get; set; } = string.Empty; // Küçük hayvan, Cerrahi, Egzotik vb.

        [StringLength(500)]
        public string? Bio { get; set; }

        public int ClinicId { get; set; }
        public Clinic? Clinic { get; set; }

        // Navigation Properties
        public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
        public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}