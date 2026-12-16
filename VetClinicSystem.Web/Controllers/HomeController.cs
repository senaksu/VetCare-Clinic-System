using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Models.ViewModels;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// Ziyaretçi ana sayfa vitrini (gerçek klinik, hizmet ve hekim verileriyle), rol bazlı giriş yönlendirmesi
/// ve ortak hata/durum kodu (404/403) sayfalarını yönetir.
/// </summary>
public class HomeController : Controller
{
    private readonly IClinicManagementService _clinicService;
    private readonly IClinicCatalogService _catalogService;
    private readonly IVeterinarianManagementService _vetService;

    public HomeController(
        IClinicManagementService clinicService,
        IClinicCatalogService catalogService,
        IVeterinarianManagementService vetService)
    {
        _clinicService = clinicService;
        _catalogService = catalogService;
        _vetService = vetService;
    }

    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole(UserRoles.Admin)) return RedirectToAction("Index", "AdminDashboard");
            if (User.IsInRole(UserRoles.Veteriner)) return RedirectToAction("Index", "VetPanel");
            return RedirectToAction("Index", "MemberDashboard");
        }

        var model = new HomeShowcaseViewModel
        {
            ActiveClinics = await _clinicService.GetAllAsync(activeOnly: true),
            ActiveServices = await _catalogService.GetAllAsync(activeOnly: true),
            ActiveVeterinarians = await _vetService.GetAllAsync(activeOnly: true)
        };

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View();
    }

    public IActionResult HttpStatus(int code)
    {
        if (code == 403) return RedirectToAction("AccessDenied", "Account");
        if (code == 404) return View("NotFoundPage");
        return View("Error");
    }
}
