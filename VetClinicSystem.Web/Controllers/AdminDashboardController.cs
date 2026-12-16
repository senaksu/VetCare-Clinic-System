using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// Admin genel bakış ve klinik raporlama ekranlarını yönetir.
/// </summary>
[Authorize(Roles = UserRoles.Admin)]
public class AdminDashboardController : BaseMvcController
{
    private readonly IReportingService _reportingService;
    private readonly IClinicManagementService _clinicService;
    private readonly IClinicCatalogService _catalogService;

    public AdminDashboardController(
        IReportingService reportingService,
        IClinicManagementService clinicService,
        IClinicCatalogService catalogService)
    {
        _reportingService = reportingService;
        _clinicService = clinicService;
        _catalogService = catalogService;
    }

    public async Task<IActionResult> Index()
    {
        var dto = await _reportingService.GetAdminDashboardAsync();
        return View(dto);
    }

    public async Task<IActionResult> Reports(DateTime? fromDate, DateTime? toDate, int? clinicId, int? serviceId)
    {
        ViewBag.Clinics = await _clinicService.GetAllAsync();
        ViewBag.Services = await _catalogService.GetAllAsync();
        ViewBag.SelectedClinicId = clinicId;
        ViewBag.SelectedServiceId = serviceId;

        var report = await _reportingService.GetClinicReportAsync(fromDate, toDate, clinicId, serviceId);
        return View(report);
    }
}
