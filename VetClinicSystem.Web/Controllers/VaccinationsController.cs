using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Models.ViewModels;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// Aşı takvimi görüntüleme ve (Admin/Veteriner için) aşı kaydı CRUD işlemlerini yönetir.
/// </summary>
[Authorize]
public class VaccinationsController : BaseMvcController
{
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;
    private readonly IVeterinarianManagementService _vetService;

    public VaccinationsController(
        IVaccinationService vaccinationService,
        IPetService petService,
        IVeterinarianManagementService vetService)
    {
        _vaccinationService = vaccinationService;
        _petService = petService;
        _vetService = vetService;
    }

    public async Task<IActionResult> Index(int? petId)
    {
        if (petId.HasValue)
        {
            var result = await _vaccinationService.GetByPetIdAsync(petId.Value, CurrentUserId, CurrentUserRoles);
            if (!result.Succeeded || result.Data is null) return HandleServiceFailure(result);
            ViewBag.FilteredPetId = petId.Value;
            return View(result.Data);
        }

        var list = await _vaccinationService.GetAllForUserAsync(CurrentUserId, CurrentUserRoles);
        return View(list);
    }

    [HttpGet]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Veteriner}")]
    public async Task<IActionResult> Create(int? petId)
    {
        var model = new VaccinationFormViewModel
        {
            PetId = petId ?? 0,
            AdministeredDate = DateTime.Today,
            NextDueDate = DateTime.Today.AddYears(1)
        };
        await PopulateOptionsAsync(model);
        return View("Save", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Veteriner}")]
    public async Task<IActionResult> Create(VaccinationFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View("Save", model);
        }

        var result = await _vaccinationService.CreateAsync(new VaccinationSaveDto
        {
            PetId = model.PetId,
            VeterinarianId = model.VeterinarianId,
            VaccineName = model.VaccineName,
            AdministeredDate = model.AdministeredDate,
            NextDueDate = model.NextDueDate,
            Notes = model.Notes
        }, CurrentUserId, CurrentUserRoles);

        if (!result.Succeeded)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return HandleServiceFailure(result);
            }
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateOptionsAsync(model);
            return View("Save", model);
        }

        TempData["SuccessMessage"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Veteriner}")]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _vaccinationService.GetByIdForUserAsync(id, CurrentUserId, CurrentUserRoles);
        if (!result.Succeeded || result.Data is null) return HandleServiceFailure(result);

        var model = new VaccinationFormViewModel
        {
            Id = result.Data.Id,
            PetId = result.Data.PetId,
            VeterinarianId = result.Data.VeterinarianId,
            VaccineName = result.Data.VaccineName,
            AdministeredDate = result.Data.AdministeredDate,
            NextDueDate = result.Data.NextDueDate,
            Notes = result.Data.Notes
        };
        await PopulateOptionsAsync(model, result.Data.PetName);
        return View("Save", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Veteriner}")]
    public async Task<IActionResult> Edit(VaccinationFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View("Save", model);
        }

        var result = await _vaccinationService.UpdateAsync(new VaccinationSaveDto
        {
            Id = model.Id,
            PetId = model.PetId,
            VeterinarianId = model.VeterinarianId,
            VaccineName = model.VaccineName,
            AdministeredDate = model.AdministeredDate,
            NextDueDate = model.NextDueDate,
            Notes = model.Notes
        }, CurrentUserId, CurrentUserRoles);

        if (!result.Succeeded)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return HandleServiceFailure(result);
            }
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateOptionsAsync(model);
            return View("Save", model);
        }

        TempData["SuccessMessage"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Veteriner}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _vaccinationService.DeleteAsync(id, CurrentUserId, CurrentUserRoles);
        if (!result.Succeeded && result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
        {
            return HandleServiceFailure(result);
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateOptionsAsync(VaccinationFormViewModel model, string? fallbackPetLabel = null)
    {
        var pets = await _petService.GetForUserAsync(CurrentUserId, CurrentUserRoles);
        model.PetOptions = pets.Select(p => new SelectListItem($"{p.Name} ({p.Species} - {p.OwnerName})", p.Id.ToString())).ToList();
        if (model.PetId > 0 && model.PetOptions.All(o => o.Value != model.PetId.ToString()) && !string.IsNullOrEmpty(fallbackPetLabel))
        {
            model.PetOptions.Add(new SelectListItem(fallbackPetLabel, model.PetId.ToString(), true));
        }

        if (User.IsInRole(UserRoles.Admin))
        {
            var vets = await _vetService.GetAllAsync(activeOnly: true);
            model.VeterinarianOptions = vets.Select(v => new SelectListItem(v.FullName, v.Id.ToString())).ToList();
        }
    }
}
