using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// Admin yetkisiyle klinik hizmetlerinin (süre ve ücret dahil) CRUD işlemlerini yönetir.
/// </summary>
[Authorize(Roles = UserRoles.Admin)]
public class ClinicServicesController : BaseMvcController
{
    private readonly IClinicCatalogService _catalogService;
    private readonly IClinicManagementService _clinicService;

    public ClinicServicesController(
        IClinicCatalogService catalogService,
        IClinicManagementService clinicService)
    {
        _catalogService = catalogService;
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index(int? clinicId)
    {
        ViewBag.Clinics = await _clinicService.GetAllAsync();
        ViewBag.SelectedClinicId = clinicId;
        var services = await _catalogService.GetAllAsync(clinicId);
        return View(services);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateClinicsAsync();
        return View("Save", new ClinicServiceSaveDto { DurationMinutes = 30, Price = 500 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicServiceSaveDto model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateClinicsAsync();
            return View("Save", model);
        }

        var result = await _catalogService.CreateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateClinicsAsync();
            return View("Save", model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _catalogService.GetByIdAsync(id);
        if (!result.Succeeded || result.Data is null) return HandleServiceFailure(result);

        await PopulateClinicsAsync();
        return View("Save", new ClinicServiceSaveDto
        {
            Id = result.Data.Id,
            ClinicId = result.Data.ClinicId,
            Name = result.Data.Name,
            Description = result.Data.Description,
            DurationMinutes = result.Data.DurationMinutes,
            Price = result.Data.Price,
            IsActive = result.Data.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ClinicServiceSaveDto model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateClinicsAsync();
            return View("Save", model);
        }

        var result = await _catalogService.UpdateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateClinicsAsync();
            return View("Save", model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _catalogService.DeleteAsync(id);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateClinicsAsync()
    {
        var clinics = await _clinicService.GetAllAsync();
        ViewBag.ClinicOptions = clinics.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();
    }
}
