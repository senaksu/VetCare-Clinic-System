using VetClinicSystem.Web.Models.DTOs;

namespace VetClinicSystem.Web.Services.Interfaces;

/// <summary>
/// Veteriner hekim profilleri, hizmet yetkileri ve haftalık müsaitlik saatlerini yönetir.
/// </summary>
public interface IVeterinarianManagementService
{
    Task<List<VeterinarianDto>> GetAllAsync(int? clinicId = null, int? serviceId = null, bool activeOnly = false);
    Task<ServiceResult<VeterinarianDto>> GetByIdAsync(int id);
    Task<ServiceResult<VeterinarianDto>> GetByUserIdAsync(string userId);
    Task<ServiceResult<VeterinarianDto>> CreateAsync(VeterinarianCreateDto dto);
    Task<ServiceResult<VeterinarianDto>> UpdateAsync(VeterinarianUpdateDto dto);
    Task<ServiceResult> DeleteAsync(int id);
    Task<ServiceResult<List<VeterinarianAvailabilityDto>>> GetAvailabilitiesAsync(int veterinarianId);
    Task<ServiceResult> SaveAvailabilitiesAsync(int veterinarianId, List<VeterinarianAvailabilityDto> items, string currentUserId, bool isAdmin);
    Task<ServiceResult<List<VeterinarianBlockedSlotDto>>> GetBlockedSlotsAsync(int veterinarianId, bool upcomingOnly = true);
    Task<ServiceResult<VeterinarianBlockedSlotDto>> AddBlockedSlotAsync(VeterinarianBlockedSlotCreateDto dto, string currentUserId, bool isAdmin);
    Task<ServiceResult> DeleteBlockedSlotAsync(int blockedSlotId, string currentUserId, bool isAdmin);
}
