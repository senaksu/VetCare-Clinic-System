using System.ComponentModel.DataAnnotations;

namespace VetClinicManagementSystem.Models.Entities
{
    public class VaccineRecord
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(120)]
        public string VaccineName { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime AdministeredDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? NextDueDate { get; set; }

        [StringLength(300)]
        public string? Notes { get; set; }

        public int PetId { get; set; }
        public Pet? Pet { get; set; }
    }
}