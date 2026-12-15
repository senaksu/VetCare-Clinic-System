using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Web.Data;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Entities;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Services.Implementations;

/// <summary>
/// Evcil hayvan aşı kayıtlarını ve yaklaşan/gecikmiş aşı takvimini IDOR korumasıyla yönetir.
/// </summary>
public class VaccinationService : IVaccinationService
{
    private readonly ApplicationDbContext _context;

    public VaccinationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<List<VaccinationRecordDto>>> GetByPetIdAsync(
        int petId,
        string userId,
        IReadOnlyCollection<string> roles)
    {
        var pet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == petId);
        if (pet is null)
        {
            return ServiceResult<List<VaccinationRecordDto>>.NotFound("Evcil hayvan bulunamadı.");
        }

        if (!await CanAccessPetAsync(pet, userId, roles))
        {
            return ServiceResult<List<VaccinationRecordDto>>.Forbidden("Başka bir üyeye ait hayvanın aşı kayıtlarını görüntüleyemezsiniz.");
        }

        var today = DateTime.Today;
        var records = await _context.VaccinationRecords
            .AsNoTracking()
            .Include(vr => vr.Pet)
            .Include(vr => vr.Veterinarian)
            .Where(vr => vr.PetId == petId)
            .OrderByDescending(vr => vr.AdministeredDate)
            .ToListAsync();

        return ServiceResult<List<VaccinationRecordDto>>.Ok(
            records.Select(r => ServiceHelpers.ToVaccinationDto(r, today)).ToList());
    }

    public async Task<ServiceResult<List<VaccinationRecordDto>>> GetByPetNameAsync(
        string petName,
        string userId,
        IReadOnlyCollection<string> roles)
    {
        if (string.IsNullOrWhiteSpace(petName))
        {
            return ServiceResult<List<VaccinationRecordDto>>.Validation("Evcil hayvan adı boş olamaz.");
        }

        var normalized = petName.Trim().ToLower();
        var matchingPetsQuery = _context.Pets.AsNoTracking().Where(p => p.Name.ToLower() == normalized);

        if (ServiceHelpers.IsAdmin(roles))
        {
            // Admin tüm eşleşenleri görebilir
        }
        else if (ServiceHelpers.IsVeterinarian(roles))
        {
            matchingPetsQuery = matchingPetsQuery.Where(p =>
                p.Appointments.Any(a => a.Veterinarian != null && a.Veterinarian.UserId == userId) ||
                p.Vaccinations.Any(v => v.Veterinarian != null && v.Veterinarian.UserId == userId));
        }
        else
        {
            matchingPetsQuery = matchingPetsQuery.Where(p => p.OwnerId == userId);
        }

        var petIds = await matchingPetsQuery.Select(p => p.Id).ToListAsync();
        if (petIds.Count == 0)
        {
            return ServiceResult<List<VaccinationRecordDto>>.NotFound($"Size ait '{petName.Trim()}' isimli bir evcil hayvan bulunamadı.");
        }

        var today = DateTime.Today;
        var records = await _context.VaccinationRecords
            .AsNoTracking()
            .Include(vr => vr.Pet)
            .Include(vr => vr.Veterinarian)
            .Where(vr => petIds.Contains(vr.PetId))
            .OrderByDescending(vr => vr.AdministeredDate)
            .ToListAsync();

        return ServiceResult<List<VaccinationRecordDto>>.Ok(
            records.Select(r => ServiceHelpers.ToVaccinationDto(r, today)).ToList());
    }

    public async Task<List<VaccinationRecordDto>> GetAllForUserAsync(string userId, IReadOnlyCollection<string> roles)
    {
        var query = _context.VaccinationRecords
            .AsNoTracking()
            .Include(vr => vr.Pet)
            .Include(vr => vr.Veterinarian)
            .AsQueryable();

        if (ServiceHelpers.IsAdmin(roles))
        {
            // Admin tümünü görür
        }
        else if (ServiceHelpers.IsVeterinarian(roles))
        {
            query = query.Where(vr =>
                (vr.Veterinarian != null && vr.Veterinarian.UserId == userId) ||
                vr.Pet!.Appointments.Any(a => a.Veterinarian != null && a.Veterinarian.UserId == userId));
        }
        else
        {
            query = query.Where(vr => vr.Pet!.OwnerId == userId);
        }

        var today = DateTime.Today;
        var records = await query
            .OrderBy(vr => vr.NextDueDate ?? DateTime.MaxValue)
            .ThenByDescending(vr => vr.AdministeredDate)
            .ToListAsync();

        return records.Select(r => ServiceHelpers.ToVaccinationDto(r, today)).ToList();
    }

    public async Task<ServiceResult<VaccinationRecordDto>> GetByIdForUserAsync(
        int id,
        string userId,
        IReadOnlyCollection<string> roles)
    {
        var record = await _context.VaccinationRecords
            .AsNoTracking()
            .Include(vr => vr.Pet)
            .Include(vr => vr.Veterinarian)
            .FirstOrDefaultAsync(vr => vr.Id == id);

        if (record is null || record.Pet is null)
        {
            return ServiceResult<VaccinationRecordDto>.NotFound("Aşı kaydı bulunamadı.");
        }

        var isAdministeringVet = ServiceHelpers.IsVeterinarian(roles) && record.Veterinarian?.UserId == userId;
        if (!isAdministeringVet && !await CanAccessPetAsync(record.Pet, userId, roles))
        {
            return ServiceResult<VaccinationRecordDto>.Forbidden("Bu aşı kaydını görüntüleme yetkiniz yok.");
        }

        return ServiceResult<VaccinationRecordDto>.Ok(ServiceHelpers.ToVaccinationDto(record, DateTime.Today));
    }

    public async Task<ServiceResult<VaccinationRecordDto>> CreateAsync(
        VaccinationSaveDto dto,
        string userId,
        IReadOnlyCollection<string> roles)
    {
        var pet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == dto.PetId);
        if (pet is null)
        {
            return ServiceResult<VaccinationRecordDto>.NotFound("Evcil hayvan bulunamadı.");
        }

        // Yalnızca Admin veya ilgili hastanın hekimi (randevusu olan) ya da hayvanın sahibi (geçmiş kayıt ekleme için) ekleyebilir?
        // İş kuralı: Aşı kaydını Admin veya bu hayvana randevusu olan Veteriner hekim girebilir.
        int? resolvedVetId = dto.VeterinarianId;
        if (ServiceHelpers.IsVeterinarian(roles) && !ServiceHelpers.IsAdmin(roles))
        {
            var vet = await _context.Veterinarians.AsNoTracking().FirstOrDefaultAsync(v => v.UserId == userId);
            if (vet is null)
            {
                return ServiceResult<VaccinationRecordDto>.Forbidden("Veteriner profili bulunamadı.");
            }

            var hasPatientLink = await _context.Appointments.AnyAsync(a => a.PetId == pet.Id && a.VeterinarianId == vet.Id)
                || await _context.VaccinationRecords.AnyAsync(vr => vr.PetId == pet.Id && vr.VeterinarianId == vet.Id);
            if (!hasPatientLink)
            {
                return ServiceResult<VaccinationRecordDto>.Forbidden("Yalnızca randevusu size atanmış hastalara aşı kaydı girebilirsiniz.");
            }

            resolvedVetId = vet.Id;
        }
        else if (!ServiceHelpers.IsAdmin(roles))
        {
            return ServiceResult<VaccinationRecordDto>.Forbidden("Aşı kaydı ekleme yetkisi yalnızca Veteriner Hekim veya Admin rolüne aittir.");
        }

        if (dto.NextDueDate.HasValue && dto.NextDueDate.Value.Date < dto.AdministeredDate.Date)
        {
            return ServiceResult<VaccinationRecordDto>.Validation("Bir sonraki doz tarihi, uygulama tarihinden önce olamaz.");
        }

        if (resolvedVetId.HasValue && !await _context.Veterinarians.AnyAsync(v => v.Id == resolvedVetId.Value))
        {
            return ServiceResult<VaccinationRecordDto>.Validation("Seçilen veteriner hekim bulunamadı.");
        }

        var entity = new VaccinationRecord
        {
            PetId = dto.PetId,
            VeterinarianId = resolvedVetId,
            VaccineName = dto.VaccineName.Trim(),
            AdministeredDate = dto.AdministeredDate.Date,
            NextDueDate = dto.NextDueDate?.Date,
            Notes = dto.Notes?.Trim()
        };

        _context.VaccinationRecords.Add(entity);
        await _context.SaveChangesAsync();

        return await GetByIdForUserAsync(entity.Id, userId, roles);
    }

    public async Task<ServiceResult<VaccinationRecordDto>> UpdateAsync(
        VaccinationSaveDto dto,
        string userId,
        IReadOnlyCollection<string> roles)
    {
        var entity = await _context.VaccinationRecords
            .Include(vr => vr.Veterinarian)
            .FirstOrDefaultAsync(vr => vr.Id == dto.Id);

        if (entity is null)
        {
            return ServiceResult<VaccinationRecordDto>.NotFound("Güncellenecek aşı kaydı bulunamadı.");
        }

        if (!ServiceHelpers.IsAdmin(roles))
        {
            if (!ServiceHelpers.IsVeterinarian(roles) || entity.Veterinarian?.UserId != userId)
            {
                return ServiceResult<VaccinationRecordDto>.Forbidden("Yalnızca kendi girdiğiniz aşı kayıtlarını güncelleyebilirsiniz.");
            }
        }

        if (dto.NextDueDate.HasValue && dto.NextDueDate.Value.Date < dto.AdministeredDate.Date)
        {
            return ServiceResult<VaccinationRecordDto>.Validation("Bir sonraki doz tarihi, uygulama tarihinden önce olamaz.");
        }

        entity.VaccineName = dto.VaccineName.Trim();
        entity.AdministeredDate = dto.AdministeredDate.Date;
        entity.NextDueDate = dto.NextDueDate?.Date;
        entity.Notes = dto.Notes?.Trim();

        if (ServiceHelpers.IsAdmin(roles))
        {
            entity.VeterinarianId = dto.VeterinarianId;
        }

        await _context.SaveChangesAsync();
        return await GetByIdForUserAsync(entity.Id, userId, roles);
    }

    public async Task<ServiceResult> DeleteAsync(int id, string userId, IReadOnlyCollection<string> roles)
    {
        var entity = await _context.VaccinationRecords
            .Include(vr => vr.Veterinarian)
            .FirstOrDefaultAsync(vr => vr.Id == id);

        if (entity is null)
        {
            return ServiceResult.NotFound("Silinecek aşı kaydı bulunamadı.");
        }

        if (!ServiceHelpers.IsAdmin(roles))
        {
            if (!ServiceHelpers.IsVeterinarian(roles) || entity.Veterinarian?.UserId != userId)
            {
                return ServiceResult.Forbidden("Bu aşı kaydını silme yetkiniz yok.");
            }
        }

        _context.VaccinationRecords.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Aşı kaydı silindi.");
    }

    private async Task<bool> CanAccessPetAsync(Pet pet, string userId, IReadOnlyCollection<string> roles)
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
