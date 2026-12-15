using VetClinicSystem.Web.Models.DTOs;

namespace VetClinicSystem.Web.Services.Interfaces;

/// <summary>
/// Çoklu veteriner kliniği tanımlama, güncelleme ve listeleme işlemlerini yönetir.
/// </summary>
public interface IClinicManagementService
{
    Task<List<ClinicDto>> GetAllAsync(bool activeOnly = false);
    Task<ServiceResult<ClinicDto>> GetByIdAsync(int id);
    Task<ServiceResult<ClinicDto>> CreateAsync(ClinicSaveDto dto);
    Task<ServiceResult<ClinicDto>> UpdateAsync(ClinicSaveDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
