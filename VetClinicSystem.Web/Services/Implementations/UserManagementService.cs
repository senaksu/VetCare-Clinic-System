using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Web.Data;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Entities;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Services.Implementations;

/// <summary>
/// Kullanıcı ve rol yönetimi işlemlerini ASP.NET Core Identity üzerinden yürütür.
/// </summary>
public class UserManagementService : IUserManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserManagementService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<UserSummaryDto>> GetAllUsersAsync()
    {
        var users = await _context.Users
            .AsNoTracking()
            .Include(u => u.Pets)
            .Include(u => u.VeterinarianProfile)
            .OrderBy(u => u.FullName)
            .ToListAsync();

        var result = new List<UserSummaryDto>(users.Count);
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(new UserSummaryDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Roles = roles.ToList(),
                PetCount = user.Pets.Count,
                HasVeterinarianProfile = user.VeterinarianProfile is not null,
                CreatedAt = user.CreatedAt
            });
        }

        return result;
    }

    public async Task<List<UserSummaryDto>> GetMembersAsync()
    {
        var members = await _userManager.GetUsersInRoleAsync(UserRoles.Uye);
        return members
            .OrderBy(u => u.FullName)
            .Select(u => new UserSummaryDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                Roles = [UserRoles.Uye],
                CreatedAt = u.CreatedAt
            })
            .ToList();
    }

    public async Task<ServiceResult> UpdateUserRoleAsync(string targetUserId, string newRole, string currentAdminId)
    {
        string[] allowedRoles = [UserRoles.Admin, UserRoles.Veteriner, UserRoles.Uye];
        if (!allowedRoles.Contains(newRole))
        {
            return ServiceResult.Validation("Geçersiz rol seçimi.");
        }

        var user = await _context.Users
            .Include(u => u.VeterinarianProfile)
            .FirstOrDefaultAsync(u => u.Id == targetUserId);
        if (user is null)
        {
            return ServiceResult.NotFound("Kullanıcı bulunamadı.");
        }

        if (user.Id == currentAdminId && newRole != UserRoles.Admin)
        {
            return ServiceResult.Validation("Kendi Admin yetkinizi kaldıramazsınız.");
        }

        if (newRole == UserRoles.Veteriner && user.VeterinarianProfile is null)
        {
            return ServiceResult.Validation("Hekim profili olmayan bir kullanıcı doğrudan Veteriner rolüne geçirilemez. Lütfen 'Veteriner Hekimler > Yeni Hekim Ekle' ekranından klinik ve uzmanlık bilgisiyle oluşturun.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
        }

        var addResult = await _userManager.AddToRoleAsync(user, newRole);
        if (!addResult.Succeeded)
        {
            return ServiceResult.Validation("Rol güncellenemedi: " + string.Join(" ", addResult.Errors.Select(e => e.Description)));
        }

        if (user.VeterinarianProfile is not null)
        {
            user.VeterinarianProfile.IsActive = newRole == UserRoles.Veteriner;
            await _context.SaveChangesAsync();
        }

        return ServiceResult.Ok($"{user.FullName} kullanıcısının rolü '{newRole}' olarak güncellendi.");
    }
}
