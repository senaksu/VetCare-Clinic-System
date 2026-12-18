using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.ApiControllers;

/// <summary>
/// Yetkili kullanıcının erişebildiği evcil hayvanlar ve aşı geçmişi/yaklaşan aşılar için REST API uçları.
/// </summary>
[Authorize]
[Route("api/pets")]
public class PetsApiController : BaseApiController
{
    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;

    public PetsApiController(
        IPetService petService,
        IVaccinationService vaccinationService)
    {
        _petService = petService;
        _vaccinationService = vaccinationService;
    }

    /// <summary>Kullanıcının yetkisi kapsamındaki evcil hayvanları arama terimine göre listeler.</summary>
    [HttpGet]
    public async Task<ActionResult<List<PetDto>>> GetPets([FromQuery] string? search = null)
    {
        var pets = await _petService.GetForUserAsync(CurrentUserId, CurrentUserRoles, search);
        return Ok(pets);
    }

    /// <summary>Belirtilen evcil hayvanın detayını IDOR kontrolüyle döner.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetPet(int id)
    {
        var result = await _petService.GetByIdForUserAsync(id, CurrentUserId, CurrentUserRoles);
        return result.Succeeded ? Ok(result.Data) : MapError(result);
    }

    /// <summary>Bir evcil hayvanın aşı geçmişini ve yaklaşan/gecikmiş aşılarını getirir.</summary>
    [HttpGet("{petId:int}/vaccinations")]
    public async Task<IActionResult> GetPetVaccinations(int petId, [FromQuery] bool upcomingOnly = false)
    {
        var result = await _vaccinationService.GetByPetIdAsync(petId, CurrentUserId, CurrentUserRoles);
        if (!result.Succeeded || result.Data is null)
        {
            return MapError(result);
        }

        var items = upcomingOnly
            ? result.Data.Where(v => v.DueStatus is VaccinationDueStatus.Yaklasiyor or VaccinationDueStatus.Gecikti).ToList()
            : result.Data;

        return Ok(items);
    }
}
