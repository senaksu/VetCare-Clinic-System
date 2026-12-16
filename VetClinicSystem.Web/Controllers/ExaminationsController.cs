using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// Muayene kayıtlarının listelenmesi ve yalnızca ilgili hekim tarafından girilmesini yönetir.
/// </summary>
[Authorize]
public class ExaminationsController : BaseMvcController
{
    private readonly IExaminationService _examinationService;
    private readonly IAppointmentService _appointmentService;

    public ExaminationsController(
        IExaminationService examinationService,
        IAppointmentService appointmentService)
    {
        _examinationService = examinationService;
        _appointmentService = appointmentService;
    }

    public async Task<IActionResult> Index(int? petId)
    {
        var notes = await _examinationService.GetForUserAsync(CurrentUserId, CurrentUserRoles, petId);
        return View(notes);
    }

    [HttpGet]
    [Authorize(Roles = UserRoles.Veteriner)]
    public async Task<IActionResult> Save(int appointmentId)
    {
        var apptResult = await _appointmentService.GetByIdForUserAsync(appointmentId, CurrentUserId, CurrentUserRoles);
        if (!apptResult.Succeeded || apptResult.Data is null) return HandleServiceFailure(apptResult);

        ViewBag.Appointment = apptResult.Data;

        var existing = await _examinationService.GetByAppointmentIdAsync(appointmentId, CurrentUserId, CurrentUserRoles);
        if (existing.Succeeded && existing.Data is not null)
        {
            return View(new ExaminationNoteSaveDto
            {
                AppointmentId = appointmentId,
                Diagnosis = existing.Data.Diagnosis,
                TreatmentNotes = existing.Data.TreatmentNotes
            });
        }

        return View(new ExaminationNoteSaveDto { AppointmentId = appointmentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = UserRoles.Veteriner)]
    public async Task<IActionResult> Save(ExaminationNoteSaveDto model)
    {
        if (!ModelState.IsValid)
        {
            var appt = await _appointmentService.GetByIdForUserAsync(model.AppointmentId, CurrentUserId, CurrentUserRoles);
            ViewBag.Appointment = appt.Data;
            return View(model);
        }

        var result = await _examinationService.SaveNoteAsync(model, CurrentUserId, CurrentUserRoles);
        if (!result.Succeeded)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return HandleServiceFailure(result);
            }
            ModelState.AddModelError(string.Empty, result.Message);
            var appt = await _appointmentService.GetByIdForUserAsync(model.AppointmentId, CurrentUserId, CurrentUserRoles);
            ViewBag.Appointment = appt.Data;
            return View(model);
        }

        TempData["SuccessMessage"] = "Muayene notu kaydedildi.";
        return RedirectToAction("Details", "Appointments", new { id = model.AppointmentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Veteriner}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _examinationService.DeleteNoteAsync(id, CurrentUserId, CurrentUserRoles);
        if (!result.Succeeded && result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
        {
            return HandleServiceFailure(result);
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
