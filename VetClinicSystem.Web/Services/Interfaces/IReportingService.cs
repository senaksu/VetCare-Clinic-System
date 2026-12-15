using VetClinicSystem.Web.Models.DTOs;

namespace VetClinicSystem.Web.Services.Interfaces;

/// <summary>
/// REST API ve paneller için LINQ tabanlı istatistik, ciro ve rol bazlı özet raporları üretir.
/// </summary>
public interface IReportingService
{
    Task<ClinicReportSummaryDto> GetClinicReportAsync(DateTime? fromDate = null, DateTime? toDate = null, int? clinicId = null, int? serviceId = null);
    Task<AdminDashboardDto> GetAdminDashboardAsync();
    Task<ServiceResult<VeterinarianDashboardDto>> GetVeterinarianDashboardAsync(string userId);
    Task<MemberDashboardDto> GetMemberDashboardAsync(string userId);
}
