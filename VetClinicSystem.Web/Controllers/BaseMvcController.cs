using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.ViewModels;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// MVC Controller'ların ortak kullanıcı kimliği, rol okuma ve servis hata dönüşümlerini merkezileştirir.
/// </summary>
public abstract class BaseMvcController : Controller
{
    protected string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    protected IReadOnlyCollection<string> CurrentUserRoles =>
        User.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).ToList();

    protected IActionResult HandleServiceFailure(ServiceResult result) => result.ErrorType switch
    {
        ServiceErrorType.Unauthorized => Challenge(),
        ServiceErrorType.Forbidden => Forbid(),
        ServiceErrorType.NotFound => NotFound(),
        _ => BadRequest(result.Message)
    };

    protected static List<AvailabilityDayRowViewModel> BuildWeekRows(List<VeterinarianAvailabilityDto> existing)
    {
        (DayOfWeek Day, string Label)[] orderedDays =
        [
            (DayOfWeek.Monday, "Pazartesi"),
            (DayOfWeek.Tuesday, "Salı"),
            (DayOfWeek.Wednesday, "Çarşamba"),
            (DayOfWeek.Thursday, "Perşembe"),
            (DayOfWeek.Friday, "Cuma"),
            (DayOfWeek.Saturday, "Cumartesi"),
            (DayOfWeek.Sunday, "Pazar")
        ];

        return orderedDays.Select(d =>
        {
            var match = existing.FirstOrDefault(x => x.DayOfWeek == d.Day);
            return new AvailabilityDayRowViewModel
            {
                DayOfWeek = d.Day,
                DayLabel = d.Label,
                IsAvailable = match?.IsAvailable ?? false,
                StartTime = match?.StartTime ?? new TimeSpan(9, 0, 0),
                EndTime = match?.EndTime ?? new TimeSpan(17, 0, 0),
                BreakStartTime = match?.BreakStartTime,
                BreakEndTime = match?.BreakEndTime
            };
        }).ToList();
    }
}
