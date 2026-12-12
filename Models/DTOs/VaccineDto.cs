namespace VetClinicManagementSystem.Models.DTOs
{
    public class VaccineDto
    {
        public int Id { get; set; }
        public string PetName { get; set; } = string.Empty;
        public string VaccineName { get; set; } = string.Empty;
        public DateTime AdministeredDate { get; set; }
        public DateTime? NextDueDate { get; set; }
        public bool IsUpcoming => NextDueDate.HasValue && NextDueDate.Value >= DateTime.Today;
    }
}