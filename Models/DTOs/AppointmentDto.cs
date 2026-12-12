namespace VetClinicManagementSystem.Models.DTOs
{
    public class AppointmentDto
    {
        public int Id { get; set; }
        public DateTime AppointmentDateTime { get; set; }
        public int DurationMinutes { get; set; }
        public decimal TotalPrice { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? ExaminationNotes { get; set; }
        public string PetName { get; set; } = string.Empty;
        public string VeterinarianName { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
    }

    public class CreateAppointmentDto
    {
        public int PetId { get; set; }
        public int VeterinarianId { get; set; }
        public int ServiceItemId { get; set; }
        public DateTime AppointmentDateTime { get; set; }
    }
}
