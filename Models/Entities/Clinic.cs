using System.ComponentModel.DataAnnotations;

namespace VetClinicManagementSystem.Models.Entities
{
    public class Clinic
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(300)]
        public string Address { get; set; } = string.Empty;

        [Required]
        [Phone]
        public string PhoneNumber { get; set; } = string.Empty;

        public TimeSpan OpeningTime { get; set; } = new TimeSpan(9, 0, 0);
        public TimeSpan ClosingTime { get; set; } = new TimeSpan(19, 0, 0);

        // Navigation Properties
        public ICollection<ServiceItem> Services { get; set; } = new List<ServiceItem>();
        public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
    }
}
