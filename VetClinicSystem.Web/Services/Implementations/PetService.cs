using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Web.Data;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Entities;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Services.Implementations;

/// <summary>
/// Evcil hayvan CRUD işlemlerini yürütür ve rol/sahiplik bazlı IDOR güvenlik sınırlarını uygular.
/// </summary>
public class PetService : IPetService
{
    private readonly ApplicationDbContext _context;

    public PetService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<PetDto>> GetForUserAsync(string userId, IReadOnlyCollection<string> roles, string? searchTerm = null)
    {
        var query = _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .AsQueryable();

        if (ServiceHelpers.IsAdmin(roles))
        {
            // Admin tüm kayıtları görebilir
        }
        else if (ServiceHelpers.IsVeterinarian(roles))
        {
            // Veteriner yalnızca kendisine randevusu olan hastaları görür
            var vetId = await _context.Veterinarians
                .Where(v => v.UserId == userId)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync();

            if (!vetId.HasValue)
            {
                return [];
            }

            query = query.Where(p =>
                p.Appointments.Any(a => a.VeterinarianId == vetId.Value) ||
                p.Vaccinations.Any(v => v.VeterinarianId == vetId.Value));
        }
        else
        {
            // Üye yalnızca kendi evcil hayvanlarını görür
            query = query.Where(p => p.OwnerId == userId);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Species.ToLower().Contains(term) ||
                p.Breed.ToLower().Contains(term));
        }

        var pets = await query.OrderBy(p => p.Name).ToListAsync();
        return pets.Select(ServiceHelpers.ToPetDto).ToList();
    }

    public async Task<ServiceResult<PetDto>> GetByIdForUserAsync(int petId, string userId, IReadOnlyCollection<string> roles)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet is null)
        {
            return ServiceResult<PetDto>.NotFound("Evcil hayvan bulunamadı.");
        }

        if (!await CanReadPetAsync(pet, userId, roles))
        {
            return ServiceResult<PetDto>.Forbidden("Başka bir üyeye ait evcil hayvan kaydını görüntüleyemezsiniz.");
        }

        return ServiceResult<PetDto>.Ok(ServiceHelpers.ToPetDto(pet));
    }

    public async Task<ServiceResult<PetDto>> CreateAsync(PetSaveDto dto, string userId, IReadOnlyCollection<string> roles)
    {
        if (dto.BirthDate.Date > DateTime.Today)
        {
            return ServiceResult<PetDto>.Validation("Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        var targetOwnerId = ServiceHelpers.IsAdmin(roles) && !string.IsNullOrWhiteSpace(dto.OwnerId)
            ? dto.OwnerId
            : userId;

        if (!await _context.Users.AnyAsync(u => u.Id == targetOwnerId))
        {
            return ServiceResult<PetDto>.Validation("Belirtilen hayvan sahibi kullanıcı bulunamadı.");
        }

        var pet = new Pet
        {
            OwnerId = targetOwnerId,
            Name = dto.Name.Trim(),
            Species = dto.Species.Trim(),
            Breed = dto.Breed.Trim(),
            BirthDate = dto.BirthDate.Date,
            WeightKg = dto.WeightKg,
            PhotoUrl = dto.PhotoUrl?.Trim()
        };

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();

        return await GetByIdForUserAsync(pet.Id, userId, roles);
    }

    public async Task<ServiceResult<PetDto>> UpdateAsync(PetSaveDto dto, string userId, IReadOnlyCollection<string> roles)
    {
        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == dto.Id);
        if (pet is null)
        {
            return ServiceResult<PetDto>.NotFound("Güncellenecek evcil hayvan bulunamadı.");
        }

        // IDOR kontrolü: Yalnızca Admin veya hayvanın gerçek sahibi düzenleyebilir
        if (!ServiceHelpers.IsAdmin(roles) && pet.OwnerId != userId)
        {
            return ServiceResult<PetDto>.Forbidden("Başka bir üyeye ait evcil hayvanı düzenleyemezsiniz.");
        }

        if (dto.BirthDate.Date > DateTime.Today)
        {
            return ServiceResult<PetDto>.Validation("Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        pet.Name = dto.Name.Trim();
        pet.Species = dto.Species.Trim();
        pet.Breed = dto.Breed.Trim();
        pet.BirthDate = dto.BirthDate.Date;
        pet.WeightKg = dto.WeightKg;
        pet.PhotoUrl = dto.PhotoUrl?.Trim();

        if (ServiceHelpers.IsAdmin(roles) && !string.IsNullOrWhiteSpace(dto.OwnerId))
        {
            if (!await _context.Users.AnyAsync(u => u.Id == dto.OwnerId))
            {
                return ServiceResult<PetDto>.Validation("Yeni sahip kullanıcı bulunamadı.");
            }
            pet.OwnerId = dto.OwnerId;
        }

        await _context.SaveChangesAsync();
        return await GetByIdForUserAsync(pet.Id, userId, roles);
    }

    public async Task<ServiceResult> DeleteAsync(int petId, string userId, IReadOnlyCollection<string> roles)
    {
        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == petId);
        if (pet is null)
        {
            return ServiceResult.NotFound("Silinecek evcil hayvan bulunamadı.");
        }

        // IDOR kontrolü: Yalnızca Admin veya hayvanın gerçek sahibi silebilir
        if (!ServiceHelpers.IsAdmin(roles) && pet.OwnerId != userId)
        {
            return ServiceResult.Forbidden("Başka bir üyeye ait evcil hayvanı silemezsiniz.");
        }

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.PetId == petId);
        if (hasAppointments)
        {
            return ServiceResult.Conflict("Bu evcil hayvana ait randevu kayıtları bulunduğu için silinemez.");
        }

        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Evcil hayvan kaydı silindi.");
    }

    private async Task<bool> CanReadPetAsync(Pet pet, string userId, IReadOnlyCollection<string> roles)
    {
        if (ServiceHelpers.IsAdmin(roles) || pet.OwnerId == userId)
        {
            return true;
        }

        if (ServiceHelpers.IsVeterinarian(roles))
        {
            return await _context.Appointments.AnyAsync(a =>
                       a.PetId == pet.Id &&
                       a.Veterinarian != null &&
                       a.Veterinarian.UserId == userId)
                || await _context.VaccinationRecords.AnyAsync(vr =>
                       vr.PetId == pet.Id &&
                       vr.Veterinarian != null &&
                       vr.Veterinarian.UserId == userId);
        }

        return false;
    }
}
