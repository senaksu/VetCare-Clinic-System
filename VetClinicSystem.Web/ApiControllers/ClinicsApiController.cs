using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.ApiControllers;

/// <summary>
/// Klinikler ve kliniklerin sunduğu hizmet kataloğu için salt okunur REST API uçlarını sağlar.
/// </summary>
[Route("api/clinics")]
public class ClinicsApiController : BaseApiController
{
    private readonly IClinicManagementService _clinicService;
    private readonly IClinicCatalogService _catalogService;

    public ClinicsApiController(
        IClinicManagementService clinicService,
        IClinicCatalogService catalogService)
    {
        _clinicService = clinicService;
        _catalogService = catalogService;
    }

    /// <summary>Aktif veya tüm veteriner kliniklerini listeler.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ClinicDto>>> GetClinics([FromQuery] bool activeOnly = true)
    {
        var clinics = await _clinicService.GetAllAsync(activeOnly);
        return Ok(clinics);
    }

    /// <summary>Belirtilen kliniğe ait hizmetleri listeler.</summary>
    [HttpGet("{clinicId:int}/services")]
    public async Task<ActionResult<List<ClinicServiceDto>>> GetClinicServices(int clinicId, [FromQuery] bool activeOnly = true)
    {
        var clinicResult = await _clinicService.GetByIdAsync(clinicId);
        if (!clinicResult.Succeeded)
        {
            return NotFound(new { message = clinicResult.Message });
        }

        var services = await _catalogService.GetAllAsync(clinicId, activeOnly);
        return Ok(services);
    }
}
