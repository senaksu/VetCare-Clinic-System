using System.ComponentModel.DataAnnotations;

namespace VetClinicManagementSystem.Models.Entities
{
    public class VeterinarianAvailability
    {
        public int Id { get; set; }

        public int VeterinarianId { get; set; }
        public Veterinarian? Veterinarian { get; set; }

        [Required]
        public DayOfWeek DayOfWeek { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }
    }
}