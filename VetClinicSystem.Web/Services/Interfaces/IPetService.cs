using VetClinicSystem.Web.Models.DTOs;

namespace VetClinicSystem.Web.Services.Interfaces;

/// <summary>
/// Evcil hayvan CRUD işlemlerini ve rol/sahiplik bazlı IDOR güvenlik kontrollerini yürütür.
/// </summary>
public interface IPetService
{
    Task<List<PetDto>> GetForUserAsync(string userId, IReadOnlyCollection<string> roles, string? searchTerm = null);
    Task<ServiceResult<PetDto>> GetByIdForUserAsync(int petId, string userId, IReadOnlyCollection<string> roles);
    Task<ServiceResult<PetDto>> CreateAsync(PetSaveDto dto, string userId, IReadOnlyCollection<string> roles);
    Task<ServiceResult<PetDto>> UpdateAsync(PetSaveDto dto, string userId, IReadOnlyCollection<string> roles);
    Task<ServiceResult> DeleteAsync(int petId, string userId, IReadOnlyCollection<string> roles);
}
