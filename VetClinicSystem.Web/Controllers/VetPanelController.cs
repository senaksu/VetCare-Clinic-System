using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Models.ViewModels;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// Veteriner hekimlerin günlük çalışma ekranı ve kendi müsaitlik takvimi yönetimini sağlar.
/// </summary>
[Authorize(Roles = UserRoles.Veteriner)]
public class VetPanelController : BaseMvcController
{
    private readonly IReportingService _reportingService;
    private readonly IVeterinarianManagementService _vetService;
    private readonly IClinicManagementService _clinicService;

    public VetPanelController(
        IReportingService reportingService,
        IVeterinarianManagementService vetService,
        IClinicManagementService clinicService)
    {
        _reportingService = reportingService;
        _vetService = vetService;
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index()
    {
        var result = await _reportingService.GetVeterinarianDashboardAsync(CurrentUserId);
        if (!result.Succeeded || result.Data is null)
        {
            TempData["ErrorMessage"] = result.Message;
            return View(new VeterinarianDashboardDto());
        }

        return View(result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> Availability()
    {
        var vetResult = await _vetService.GetByUserIdAsync(CurrentUserId);
        if (!vetResult.Succeeded || vetResult.Data is null) return HandleServiceFailure(vetResult);

        var clinicResult = await _clinicService.GetByIdAsync(vetResult.Data.ClinicId);
        var clinicInfo = clinicResult.Succeeded && clinicResult.Data is not null
            ? $"{clinicResult.Data.Name} ({clinicResult.Data.OpeningTime:hh\\:mm} - {clinicResult.Data.ClosingTime:hh\\:mm})"
            : vetResult.Data.ClinicName;

        var blockedResult = await _vetService.GetBlockedSlotsAsync(vetResult.Data.Id, upcomingOnly: true);

        return View(new VeterinarianAvailabilityFormViewModel
        {
            VeterinarianId = vetResult.Data.Id,
            VeterinarianName = vetResult.Data.FullName,
            ClinicHoursInfo = clinicInfo,
            IsAdminContext = false,
            Days = BuildWeekRows(vetResult.Data.Availabilities),
            BlockedSlots = blockedResult.Data ?? []
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Availability(VeterinarianAvailabilityFormViewModel model)
    {
        var items = model.Days.Select(d => new VeterinarianAvailabilityDto
        {
            VeterinarianId = model.VeterinarianId,
            DayOfWeek = d.DayOfWeek,
            StartTime = d.StartTime,
            EndTime = d.EndTime,
            BreakStartTime = d.BreakStartTime,
            BreakEndTime = d.BreakEndTime,
            IsAvailable = d.IsAvailable
        }).ToList();

        var result = await _vetService.SaveAvailabilitiesAsync(
            model.VeterinarianId, items, CurrentUserId, isAdmin: false);

        if (!result.Succeeded)
        {
            model.IsAdminContext = false;
            model.BlockedSlots = (await _vetService.GetBlockedSlotsAsync(model.VeterinarianId, upcomingOnly: true)).Data ?? [];
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Availability));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddBlockedSlot(VeterinarianBlockedSlotCreateDto dto)
    {
        var vetResult = await _vetService.GetByUserIdAsync(CurrentUserId);
        if (!vetResult.Succeeded || vetResult.Data is null) return HandleServiceFailure(vetResult);

        dto.VeterinarianId = vetResult.Data.Id;
        var result = await _vetService.AddBlockedSlotAsync(dto, CurrentUserId, isAdmin: false);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Availability));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBlockedSlot(int id)
    {
        var result = await _vetService.DeleteBlockedSlotAsync(id, CurrentUserId, isAdmin: false);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Availability));
    }
}
