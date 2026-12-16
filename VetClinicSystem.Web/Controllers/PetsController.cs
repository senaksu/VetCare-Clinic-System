using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Models.ViewModels;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// Evcil hayvan listeleme, detay görüntüleme ve IDOR korumalı CRUD işlemlerini yönetir.
/// </summary>
[Authorize]
public class PetsController : BaseMvcController
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxPhotoBytes = 2 * 1024 * 1024;

    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IAppointmentService _appointmentService;
    private readonly IExaminationService _examinationService;
    private readonly IUserManagementService _userManagementService;
    private readonly IWebHostEnvironment _environment;

    public PetsController(
        IPetService petService,
        IVaccinationService vaccinationService,
        IAppointmentService appointmentService,
        IExaminationService examinationService,
        IUserManagementService userManagementService,
        IWebHostEnvironment environment)
    {
        _petService = petService;
        _vaccinationService = vaccinationService;
        _appointmentService = appointmentService;
        _examinationService = examinationService;
        _userManagementService = userManagementService;
        _environment = environment;
    }

    public async Task<IActionResult> Index(string? search)
    {
        ViewBag.Search = search;
        var pets = await _petService.GetForUserAsync(CurrentUserId, CurrentUserRoles, search);
        return View(pets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var petResult = await _petService.GetByIdForUserAsync(id, CurrentUserId, CurrentUserRoles);
        if (!petResult.Succeeded || petResult.Data is null) return HandleServiceFailure(petResult);

        var vacResult = await _vaccinationService.GetByPetIdAsync(id, CurrentUserId, CurrentUserRoles);
        var appts = await _appointmentService.GetForUserAsync(CurrentUserId, CurrentUserRoles);
        var exams = await _examinationService.GetForUserAsync(CurrentUserId, CurrentUserRoles, id);

        return View(new PetDetailsViewModel
        {
            Pet = petResult.Data,
            Vaccinations = vacResult.Data ?? [],
            Appointments = appts.Where(a => a.PetId == id).ToList(),
            ExaminationNotes = exams
        });
    }

    [HttpGet]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Uye}")]
    public async Task<IActionResult> Create()
    {
        var model = new PetFormViewModel();
        await PopulateOwnerOptionsIfAdminAsync(model);
        return View("Save", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Uye}")]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        var photoUrl = await TrySavePhotoAsync(model.PhotoFile);
        if (!ModelState.IsValid)
        {
            await PopulateOwnerOptionsIfAdminAsync(model);
            return View("Save", model);
        }

        var result = await _petService.CreateAsync(new PetSaveDto
        {
            OwnerId = model.OwnerId,
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg,
            PhotoUrl = photoUrl
        }, CurrentUserId, CurrentUserRoles);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateOwnerOptionsIfAdminAsync(model);
            return View("Save", model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Uye}")]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _petService.GetByIdForUserAsync(id, CurrentUserId, CurrentUserRoles);
        if (!result.Succeeded || result.Data is null) return HandleServiceFailure(result);

        var model = new PetFormViewModel
        {
            Id = result.Data.Id,
            OwnerId = result.Data.OwnerId,
            Name = result.Data.Name,
            Species = result.Data.Species,
            Breed = result.Data.Breed,
            BirthDate = result.Data.BirthDate,
            WeightKg = result.Data.WeightKg,
            ExistingPhotoUrl = result.Data.PhotoUrl
        };

        await PopulateOwnerOptionsIfAdminAsync(model);
        return View("Save", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Uye}")]
    public async Task<IActionResult> Edit(PetFormViewModel model)
    {
        var newPhotoUrl = await TrySavePhotoAsync(model.PhotoFile);
        if (!ModelState.IsValid)
        {
            await PopulateOwnerOptionsIfAdminAsync(model);
            return View("Save", model);
        }

        var result = await _petService.UpdateAsync(new PetSaveDto
        {
            Id = model.Id,
            OwnerId = model.OwnerId,
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg,
            PhotoUrl = newPhotoUrl ?? model.ExistingPhotoUrl
        }, CurrentUserId, CurrentUserRoles);

        if (!result.Succeeded)
        {
            if (result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
            {
                return HandleServiceFailure(result);
            }
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateOwnerOptionsIfAdminAsync(model);
            return View("Save", model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Uye}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _petService.DeleteAsync(id, CurrentUserId, CurrentUserRoles);
        if (!result.Succeeded && result.ErrorType is ServiceErrorType.Forbidden or ServiceErrorType.NotFound)
        {
            return HandleServiceFailure(result);
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateOwnerOptionsIfAdminAsync(PetFormViewModel model)
    {
        if (!User.IsInRole(UserRoles.Admin)) return;
        var members = await _userManagementService.GetMembersAsync();
        model.OwnerOptions = members
            .Select(m => new SelectListItem($"{m.FullName} ({m.Email})", m.Id))
            .ToList();
    }

    private async Task<string?> TrySavePhotoAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0) return null;

        if (file.Length > MaxPhotoBytes)
        {
            ModelState.AddModelError(nameof(PetFormViewModel.PhotoFile), "Fotoğraf boyutu en fazla 2 MB olabilir.");
            return null;
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
        {
            ModelState.AddModelError(nameof(PetFormViewModel.PhotoFile), "Yalnızca JPG, PNG veya WEBP formatında fotoğraf yüklenebilir.");
            return null;
        }

        var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
        var uploadDir = Path.Combine(webRoot, "uploads", "pets");
        Directory.CreateDirectory(uploadDir);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var filePath = Path.Combine(uploadDir, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/uploads/pets/{fileName}";
    }
}
