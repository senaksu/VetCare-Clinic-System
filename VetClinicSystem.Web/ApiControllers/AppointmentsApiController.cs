using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.ApiControllers;

/// <summary>
/// Randevu listeleme, oluşturma ve durum yönetimi için DTO tabanlı REST API uçlarını sağlar.
/// </summary>
[Authorize]
[Route("api/appointments")]
public class AppointmentsApiController : BaseApiController
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsApiController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    /// <summary>Kullanıcının yetkisi dahilindeki randevuları LINQ filtreleriyle listeler.</summary>
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> GetAppointments([FromQuery] AppointmentFilterDto filter)
    {
        var list = await _appointmentService.GetForUserAsync(CurrentUserId, CurrentUserRoles, filter);
        return Ok(list);
    }

    /// <summary>Tek bir randevunun detayını IDOR kontrolüyle getirir.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetAppointment(int id)
    {
        var result = await _appointmentService.GetByIdForUserAsync(id, CurrentUserId, CurrentUserRoles);
        return result.Succeeded ? Ok(result.Data) : MapError(result);
    }

    /// <summary>Çakışma ve çalışma saati kontrollerinden geçirerek 'Bekliyor' durumunda randevu oluşturur.</summary>
    [HttpPost]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Uye}")]
    public async Task<IActionResult> CreateAppointment([FromBody] AppointmentCreateDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await _appointmentService.CreateAsync(dto, CurrentUserId, CurrentUserRoles);
        if (!result.Succeeded)
        {
            return MapError(result);
        }

        var created = result.Data!.Appointment!;
        return CreatedAtAction(nameof(GetAppointment), new { id = created.Id }, created);
    }

    /// <summary>Randevu durumunu (Onaylandi, Reddedildi, Tamamlandi, IptalEdildi) rol kurallarına göre günceller.</summary>
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateAppointmentStatus(int id, [FromBody] AppointmentStatusUpdateDto dto)
    {
        var result = await _appointmentService.UpdateStatusAsync(id, dto.Status, CurrentUserId, CurrentUserRoles);
        return result.Succeeded ? Ok(result.Data) : MapError(result);
    }
}

/// <summary>
/// API üzerinden randevu durum güncelleme isteği.
/// </summary>
public class AppointmentStatusUpdateDto
{
    public AppointmentStatus Status { get; set; }
}
