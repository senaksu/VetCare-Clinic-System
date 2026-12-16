using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// Hayvan sahibi (Üye) rolü için kişisel ana sayfa özetini sunar.
/// </summary>
[Authorize(Roles = UserRoles.Uye)]
public class MemberDashboardController : BaseMvcController
{
    private readonly IReportingService _reportingService;

    public MemberDashboardController(IReportingService reportingService)
    {
        _reportingService = reportingService;
    }

    public async Task<IActionResult> Index()
    {
        var dto = await _reportingService.GetMemberDashboardAsync(CurrentUserId);
        return View(dto);
    }
}
