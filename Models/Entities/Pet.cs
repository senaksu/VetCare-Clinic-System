using System.ComponentModel.DataAnnotations;

namespace VetClinicManagementSystem.Models.Entities
{
    public class Pet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(80)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür bilgisi zorunludur.")]
        [StringLength(50)]
        public string Species { get; set; } = string.Empty; // Kedi, Köpek, Kuş vb.

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [StringLength(80)]
        public string Breed { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; }

        [Required]
        [Range(0.1, 200.0, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
        public double WeightKg { get; set; }

        public string? PhotoUrl { get; set; }

        // IDOR Koruması için Sahip ID
        [Required]
        public string OwnerId { get; set; } = string.Empty;
        public ApplicationUser? Owner { get; set; }

        // Navigation Properties
        public ICollection<VaccineRecord> VaccineRecords { get; set; } = new List<VaccineRecord>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}