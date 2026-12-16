using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Models.ViewModels;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// Admin yetkisiyle veteriner hekimlerin, uzmanlık/hizmet yetkilerinin ve haftalık müsaitliklerinin yönetimini sağlar.
/// </summary>
[Authorize(Roles = UserRoles.Admin)]
public class VeterinariansController : BaseMvcController
{
    private readonly IVeterinarianManagementService _vetService;
    private readonly IClinicManagementService _clinicService;
    private readonly IClinicCatalogService _catalogService;

    public VeterinariansController(
        IVeterinarianManagementService vetService,
        IClinicManagementService clinicService,
        IClinicCatalogService catalogService)
    {
        _vetService = vetService;
        _clinicService = clinicService;
        _catalogService = catalogService;
    }

    public async Task<IActionResult> Index(int? clinicId)
    {
        ViewBag.Clinics = await _clinicService.GetAllAsync();
        ViewBag.SelectedClinicId = clinicId;
        var vets = await _vetService.GetAllAsync(clinicId);
        return View(vets);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new VeterinarianFormViewModel();
        await PopulateFormOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "E-posta zorunludur.");
        }
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Başlangıç şifresi zorunludur.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateFormOptionsAsync(model);
            return View(model);
        }

        var result = await _vetService.CreateAsync(new VeterinarianCreateDto
        {
            ClinicId = model.ClinicId,
            FullName = model.FullName,
            Email = model.Email,
            Password = model.Password!,
            Specialty = model.Specialty,
            Bio = model.Bio,
            IsActive = model.IsActive,
            ServiceIds = model.SelectedServiceIds
        });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateFormOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Veteriner hekim oluşturuldu. Şimdi çalışma saatlerini tanımlayabilirsiniz.";
        return RedirectToAction(nameof(Availability), new { id = result.Data!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _vetService.GetByIdAsync(id);
        if (!result.Succeeded || result.Data is null) return HandleServiceFailure(result);

        var model = new VeterinarianFormViewModel
        {
            Id = result.Data.Id,
            ClinicId = result.Data.ClinicId,
            FullName = result.Data.FullName,
            Email = result.Data.Email,
            Specialty = result.Data.Specialty,
            Bio = result.Data.Bio,
            IsActive = result.Data.IsActive,
            SelectedServiceIds = result.Data.OfferedServices.Select(s => s.Id).ToList()
        };

        await PopulateFormOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(VeterinarianFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateFormOptionsAsync(model);
            return View(model);
        }

        var result = await _vetService.UpdateAsync(new VeterinarianUpdateDto
        {
            Id = model.Id,
            ClinicId = model.ClinicId,
            FullName = model.FullName,
            Specialty = model.Specialty,
            Bio = model.Bio,
            IsActive = model.IsActive,
            ServiceIds = model.SelectedServiceIds
        });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateFormOptionsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Availability(int id)
    {
        var vetResult = await _vetService.GetByIdAsync(id);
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
            IsAdminContext = true,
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
            model.VeterinarianId, items, CurrentUserId, isAdmin: true);

        if (!result.Succeeded)
        {
            model.IsAdminContext = true;
            model.BlockedSlots = (await _vetService.GetBlockedSlotsAsync(model.VeterinarianId, upcomingOnly: true)).Data ?? [];
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Availability), new { id = model.VeterinarianId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddBlockedSlot(VeterinarianBlockedSlotCreateDto dto)
    {
        var result = await _vetService.AddBlockedSlotAsync(dto, CurrentUserId, isAdmin: true);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Availability), new { id = dto.VeterinarianId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBlockedSlot(int id, int veterinarianId)
    {
        var result = await _vetService.DeleteBlockedSlotAsync(id, CurrentUserId, isAdmin: true);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Availability), new { id = veterinarianId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _vetService.DeleteAsync(id);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateFormOptionsAsync(VeterinarianFormViewModel model)
    {
        var clinics = await _clinicService.GetAllAsync();
        model.ClinicOptions = clinics.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();
        model.AllServices = await _catalogService.GetAllAsync();
    }
}
