using VetClinicSystem.Web.Models.DTOs;

namespace VetClinicSystem.Web.Services.Interfaces;

/// <summary>
/// Aşı kayıtlarının yönetimini ve geçmiş/yaklaşan/gecikmiş aşı takvimi sorgularını sağlar.
/// </summary>
public interface IVaccinationService
{
    Task<ServiceResult<List<VaccinationRecordDto>>> GetByPetIdAsync(int petId, string userId, IReadOnlyCollection<string> roles);
    Task<ServiceResult<List<VaccinationRecordDto>>> GetByPetNameAsync(string petName, string userId, IReadOnlyCollection<string> roles);
    Task<List<VaccinationRecordDto>> GetAllForUserAsync(string userId, IReadOnlyCollection<string> roles);
    Task<ServiceResult<VaccinationRecordDto>> GetByIdForUserAsync(int id, string userId, IReadOnlyCollection<string> roles);
    Task<ServiceResult<VaccinationRecordDto>> CreateAsync(VaccinationSaveDto dto, string userId, IReadOnlyCollection<string> roles);
    Task<ServiceResult<VaccinationRecordDto>> UpdateAsync(VaccinationSaveDto dto, string userId, IReadOnlyCollection<string> roles);
    Task<ServiceResult> DeleteAsync(int id, string userId, IReadOnlyCollection<string> roles);
}
