using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Controllers;

/// <summary>
/// Admin yetkisiyle kullanıcıları, hayvan sahiplerini ve sistem rollerini yönetir.
/// </summary>
[Authorize(Roles = UserRoles.Admin)]
public class UsersController : BaseMvcController
{
    private readonly IUserManagementService _userManagementService;

    public UsersController(IUserManagementService userManagementService)
    {
        _userManagementService = userManagementService;
    }

    public async Task<IActionResult> Index(string? role)
    {
        var users = await _userManagementService.GetAllUsersAsync();
        if (!string.IsNullOrWhiteSpace(role))
        {
            users = users.Where(u => u.Roles.Contains(role)).ToList();
        }
        ViewBag.RoleFilter = role;
        return View(users);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRole(string userId, string newRole)
    {
        var result = await _userManagementService.UpdateUserRoleAsync(userId, newRole, CurrentUserId);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
