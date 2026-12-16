using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Models.ViewModels;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// Randevu listeleme, dinamik müsait saat seçimiyle randevu oluşturma,
/// onay/red/iptal/tamamlama ve detay işlemlerini tek servis katmanı üzerinden yürütür.
/// </summary>
[Authorize]
public class AppointmentsController : BaseMvcController
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IClinicCatalogService _catalogService;
    private readonly IClinicManagementService _clinicService;
    private readonly IVeterinarianManagementService _vetService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IPetService petService,
        IClinicCatalogService catalogService,
        IClinicManagementService clinicService,
        IVeterinarianManagementService vetService)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _catalogService = catalogService;
        _clinicService = clinicService;
        _vetService = vetService;
    }

    public async Task<IActionResult> Index([FromQuery] AppointmentFilterDto filter)
    {
        var appointments = await _appointmentService.GetForUserAsync(CurrentUserId, CurrentUserRoles, filter);
        var clinics = await _clinicService.GetAllAsync();
        var vets = await _vetService.GetAllAsync();
        var services = await _catalogService.GetAllAsync();

        return View(new AppointmentIndexViewModel
        {
            Filter = filter,
            Appointments = appointments,
            ClinicOptions = clinics.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList(),
            VeterinarianOptions = vets.Select(v => new SelectListItem(v.FullName, v.Id.ToString())).ToList(),
            ServiceOptions = services.Select(s => new SelectListItem($"{s.ClinicName} - {s.Name}", s.Id.ToString())).ToList()
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var result = await _appointmentService.GetByIdForUserAsync(id, CurrentUserId, CurrentUserRoles);
        if (!result.Succeeded || result.Data is null) return HandleServiceFailure(result);
        return View(result.Data);
    }

    [HttpGet]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Uye}")]
    public async Task<IActionResult> Create(int? petId, int? clinicServiceId, DateTime? date)
    {
        var model = new AppointmentCreateViewModel
        {
            PetId = petId ?? 0,
            ClinicServiceId = clinicServiceId ?? 0,
            AppointmentDate = (date ?? DateTime.Today.AddDays(1)).Date
        };

        await PopulateCreateOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Uye}")]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCreateOptionsAsync(model);
            return View(model);
        }

        var result = await _appointmentService.CreateAsync(new AppointmentCreateDto
        {
            PetId = model.PetId,
            ClinicServiceId = model.ClinicServiceId,
            VeterinarianId = model.VeterinarianId,
            AppointmentDate = model.AppointmentDate,
            StartTime = model.StartTime,
            Notes = model.Notes
        }, CurrentUserId, CurrentUserRoles);

        if (!result.Succeeded)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return HandleServiceFailure(result);
            }
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateCreateOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.Data!.Appointment!.Id });
    }

    /// <summary>
    /// Randevu oluşturma ekranında AJAX ile seçilen hizmet ve tarihe göre gerçekten müsait hekim ve saatleri döner.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Uye}")]
    public async Task<IActionResult> GetAvailableSlots(int serviceId, DateTime date, int? veterinarianId = null)
    {
        var result = await _appointmentService.GetAvailableSlotsAsync(serviceId, date, veterinarianId);
        if (!result.Succeeded)
        {
            return BadRequest(new { message = result.Message });
        }

        return Json(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, AppointmentStatus newStatus, string? returnUrl = null)
    {
        var result = await _appointmentService.UpdateStatusAsync(id, newStatus, CurrentUserId, CurrentUserRoles);
        if (!result.Succeeded && result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
        {
            return HandleServiceFailure(result);
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _appointmentService.DeleteAsync(id, CurrentUserId, CurrentUserRoles);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCreateOptionsAsync(AppointmentCreateViewModel model)
    {
        var pets = await _petService.GetForUserAsync(CurrentUserId, CurrentUserRoles);
        model.PetOptions = pets.Select(p => new SelectListItem($"{p.Name} ({p.Species})", p.Id.ToString())).ToList();
        model.ServiceOptions = await _catalogService.GetAllAsync(activeOnly: true);

        if (model.ClinicServiceId > 0)
        {
            var slotsResult = await _appointmentService.GetAvailableSlotsAsync(
                model.ClinicServiceId, model.AppointmentDate);
            if (slotsResult.Succeeded && slotsResult.Data is not null)
            {
                model.AvailableVeterinarians = slotsResult.Data;
            }
        }
    }
}
