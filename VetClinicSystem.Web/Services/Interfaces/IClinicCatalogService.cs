using VetClinicSystem.Web.Models.DTOs;

namespace VetClinicSystem.Web.Services.Interfaces;

/// <summary>
/// Kliniklerin sunduğu hizmetlerin (muayene, aşı, cerrahi vb.) süre ve ücret yönetimini sağlar.
/// </summary>
public interface IClinicCatalogService
{
    Task<List<ClinicServiceDto>> GetAllAsync(int? clinicId = null, bool activeOnly = false);
    Task<ServiceResult<ClinicServiceDto>> GetByIdAsync(int id);
    Task<ServiceResult<ClinicServiceDto>> CreateAsync(ClinicServiceSaveDto dto);
    Task<ServiceResult<ClinicServiceDto>> UpdateAsync(ClinicServiceSaveDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
