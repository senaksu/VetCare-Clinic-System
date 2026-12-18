using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.ApiControllers;

/// <summary>
/// Admin yetkisiyle hizmet türüne göre randevu sayısı ve ciro raporları sunan REST API uçları.
/// </summary>
[Authorize(Roles = UserRoles.Admin)]
[Route("api/reports")]
public class ReportsApiController : BaseApiController
{
    private readonly IReportingService _reportingService;

    public ReportsApiController(IReportingService reportingService)
    {
        _reportingService = reportingService;
    }

    /// <summary>Klinik genel ciro, hizmet dağılımı, aylık trend ve tür dağılımı özetini döner.</summary>
    [HttpGet("summary")]
    public async Task<ActionResult<ClinicReportSummaryDto>> GetSummary(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int? clinicId = null,
        [FromQuery] int? serviceId = null)
    {
        var summary = await _reportingService.GetClinicReportAsync(fromDate, toDate, clinicId, serviceId);
        return Ok(summary);
    }

    /// <summary>Hizmet türüne göre randevu sayısı ve gerçekleşen ciro raporunu döner.</summary>
    [HttpGet("services-revenue")]
    public async Task<ActionResult<List<ServiceRevenueReportDto>>> GetServicesRevenue(
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int? clinicId = null)
    {
        var summary = await _reportingService.GetClinicReportAsync(fromDate, toDate, clinicId);
        return Ok(summary.ByService);
    }
}
