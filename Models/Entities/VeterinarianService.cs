namespace VetClinicManagementSystem.Models.Entities
{
    public class VeterinarianService
    {
        public int VeterinarianId { get; set; }
        public Veterinarian? Veterinarian { get; set; }

        public int ServiceItemId { get; set; }
        public ServiceItem? ServiceItem { get; set; }
    }
}