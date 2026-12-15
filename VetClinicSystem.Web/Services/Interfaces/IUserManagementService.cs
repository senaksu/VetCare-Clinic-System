using VetClinicSystem.Web.Models.DTOs;

namespace VetClinicSystem.Web.Services.Interfaces;

/// <summary>
/// Admin kullanıcı listeleme, rol atama ve hayvan sahibi seçimi işlemlerini yönetir.
/// </summary>
public interface IUserManagementService
{
    Task<List<UserSummaryDto>> GetAllUsersAsync();
    Task<List<UserSummaryDto>> GetMembersAsync();
    Task<ServiceResult> UpdateUserRoleAsync(string targetUserId, string newRole, string currentAdminId);
}
