using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.DTOs;

namespace VetClinicSystem.Web.ApiControllers;

/// <summary>
/// Tüm REST API Controller'lar için kullanıcı bilgisi okuma ve ServiceResult -> HTTP durum kodu eşlemesini merkezileştirir.
/// </summary>
[ApiController]
public abstract class BaseApiController : ControllerBase
{
    protected string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    protected IReadOnlyCollection<string> CurrentUserRoles =>
        User.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).ToList();

    protected IActionResult MapError(ServiceResult result) => result.ErrorType switch
    {
        ServiceErrorType.Unauthorized => Unauthorized(new { message = result.Message }),
        ServiceErrorType.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = result.Message }),
        ServiceErrorType.NotFound => NotFound(new { message = result.Message }),
        ServiceErrorType.Conflict => Conflict(new { message = result.Message }),
        _ => BadRequest(new { message = result.Message })
    };
}
