using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// Admin yetkisiyle çoklu klinik CRUD işlemlerini yönetir.
/// </summary>
[Authorize(Roles = UserRoles.Admin)]
public class ClinicsController : BaseMvcController
{
    private readonly IClinicManagementService _clinicService;

    public ClinicsController(IClinicManagementService clinicService)
    {
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllAsync();
        return View(clinics);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View("Save", new ClinicSaveDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicSaveDto model)
    {
        if (!ModelState.IsValid) return View("Save", model);

        var result = await _clinicService.CreateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View("Save", model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _clinicService.GetByIdAsync(id);
        if (!result.Succeeded || result.Data is null) return HandleServiceFailure(result);

        return View("Save", new ClinicSaveDto
        {
            Id = result.Data.Id,
            Name = result.Data.Name,
            Address = result.Data.Address,
            Phone = result.Data.Phone,
            OpeningTime = result.Data.OpeningTime,
            ClosingTime = result.Data.ClosingTime,
            IsActive = result.Data.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ClinicSaveDto model)
    {
        if (!ModelState.IsValid) return View("Save", model);

        var result = await _clinicService.UpdateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View("Save", model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _clinicService.DeleteAsync(id);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
