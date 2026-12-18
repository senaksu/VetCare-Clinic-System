using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.ApiControllers;

/// <summary>
/// Veteriner hekim listeleme, tarih/hizmet bazlı tüm gün slot matrisi (müsait/dolu/öğle arası/izinli)
/// ve tarih bazlı kapalı saat istisnalarını yöneten REST API uçları.
/// </summary>
[Route("api/veterinarians")]
public class VeterinariansApiController : BaseApiController
{
    private readonly IVeterinarianManagementService _vetService;
    private readonly IAppointmentService _appointmentService;

    public VeterinariansApiController(
        IVeterinarianManagementService vetService,
        IAppointmentService appointmentService)
    {
        _vetService = vetService;
        _appointmentService = appointmentService;
    }

    /// <summary>Tüm veteriner hekimleri klinik, hizmet ve aktiflik filtreleriyle listeler.</summary>
    [HttpGet]
    public async Task<ActionResult<List<VeterinarianDto>>> GetVeterinarians(
        [FromQuery] int? clinicId = null,
        [FromQuery] int? serviceId = null,
        [FromQuery] bool activeOnly = false)
    {
        var vets = await _vetService.GetAllAsync(clinicId, serviceId, activeOnly);
        return Ok(vets);
    }

    /// <summary>Belirtilen veteriner hekimin detay bilgilerini döner.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetVeterinarian(int id)
    {
        var result = await _vetService.GetByIdAsync(id);
        return result.Succeeded ? Ok(result.Data) : MapError(result);
    }

    /// <summary>Belirli bir tarihte seçilen hizmet için uygun hekimleri, boş saatleri ve dolu/kapalı slot nedenlerini getirir.</summary>
    [HttpGet("available")]
    public async Task<IActionResult> GetAvailableVeterinarians(
        [FromQuery] int serviceId,
        [FromQuery] DateTime? date = null,
        [FromQuery] int? veterinarianId = null)
    {
        if (serviceId <= 0)
        {
            return BadRequest(new { message = "Geçerli bir serviceId parametresi gereklidir." });
        }

        var targetDate = (date ?? DateTime.Today).Date;
        var result = await _appointmentService.GetAvailableSlotsAsync(serviceId, targetDate, veterinarianId);
        return result.Succeeded ? Ok(result.Data) : MapError(result);
    }

    /// <summary>Hekimin tarih bazlı kapalı saat bloklarını listeler.</summary>
    [HttpGet("{id:int}/blocked-slots")]
    public async Task<IActionResult> GetBlockedSlots(int id, [FromQuery] bool upcomingOnly = true)
    {
        var result = await _vetService.GetBlockedSlotsAsync(id, upcomingOnly);
        return result.Succeeded ? Ok(result.Data) : MapError(result);
    }

    /// <summary>Hekim veya Admin yetkisiyle belirli bir tarihe saatlik izin/mola bloğu ekler.</summary>
    [HttpPost("{id:int}/blocked-slots")]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Veteriner}")]
    public async Task<IActionResult> AddBlockedSlot(int id, [FromBody] VeterinarianBlockedSlotCreateDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        dto.VeterinarianId = id;
        var isAdmin = CurrentUserRoles.Contains(UserRoles.Admin);
        var result = await _vetService.AddBlockedSlotAsync(dto, CurrentUserId, isAdmin);
        return result.Succeeded ? StatusCode(StatusCodes.Status201Created, result.Data) : MapError(result);
    }

    /// <summary>Hekim veya Admin yetkisiyle tarih bazlı kapalı saat bloğunu kaldırır.</summary>
    [HttpDelete("blocked-slots/{blockId:int}")]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Veteriner}")]
    public async Task<IActionResult> DeleteBlockedSlot(int blockId)
    {
        var isAdmin = CurrentUserRoles.Contains(UserRoles.Admin);
        var result = await _vetService.DeleteBlockedSlotAsync(blockId, CurrentUserId, isAdmin);
        return result.Succeeded ? Ok(new { message = result.Message }) : MapError(result);
    }
}
