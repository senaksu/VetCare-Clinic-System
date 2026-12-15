using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Web.Data;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Entities;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Services.Implementations;

/// <summary>
/// Klinik hizmet kataloğu (süre ve ücret tanımlamaları) için CRUD ve doğrulama kurallarını uygular.
/// </summary>
public class ClinicCatalogService : IClinicCatalogService
{
    private readonly ApplicationDbContext _context;

    public ClinicCatalogService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<ClinicServiceDto>> GetAllAsync(int? clinicId = null, bool activeOnly = false)
    {
        var query = _context.ClinicServices
            .AsNoTracking()
            .Include(cs => cs.Clinic)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(cs => cs.ClinicId == clinicId.Value);
        }

        if (activeOnly)
        {
            query = query.Where(cs => cs.IsActive && cs.Clinic != null && cs.Clinic.IsActive);
        }

        var items = await query.OrderBy(cs => cs.Clinic!.Name).ThenBy(cs => cs.Name).ToListAsync();
        return items.Select(ServiceHelpers.ToClinicServiceDto).ToList();
    }

    public async Task<ServiceResult<ClinicServiceDto>> GetByIdAsync(int id)
    {
        var service = await _context.ClinicServices
            .AsNoTracking()
            .Include(cs => cs.Clinic)
            .FirstOrDefaultAsync(cs => cs.Id == id);

        return service is null
            ? ServiceResult<ClinicServiceDto>.NotFound("Hizmet bulunamadı.")
            : ServiceResult<ClinicServiceDto>.Ok(ServiceHelpers.ToClinicServiceDto(service));
    }

    public async Task<ServiceResult<ClinicServiceDto>> CreateAsync(ClinicServiceSaveDto dto)
    {
        var clinic = await _context.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.Id == dto.ClinicId);
        if (clinic is null)
        {
            return ServiceResult<ClinicServiceDto>.Validation("Seçilen klinik bulunamadı.");
        }

        var entity = new ClinicService
        {
            ClinicId = dto.ClinicId,
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim(),
            DurationMinutes = dto.DurationMinutes,
            Price = dto.Price,
            IsActive = dto.IsActive
        };

        _context.ClinicServices.Add(entity);
        await _context.SaveChangesAsync();

        var createdDto = ServiceHelpers.ToClinicServiceDto(entity);
        createdDto.ClinicName = clinic.Name;
        return ServiceResult<ClinicServiceDto>.Ok(createdDto, "Hizmet başarıyla eklendi.");
    }

    public async Task<ServiceResult<ClinicServiceDto>> UpdateAsync(ClinicServiceSaveDto dto)
    {
        var entity = await _context.ClinicServices
            .Include(cs => cs.Clinic)
            .FirstOrDefaultAsync(cs => cs.Id == dto.Id);

        if (entity is null)
        {
            return ServiceResult<ClinicServiceDto>.NotFound("Güncellenecek hizmet bulunamadı.");
        }

        var clinic = await _context.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.Id == dto.ClinicId);
        if (clinic is null)
        {
            return ServiceResult<ClinicServiceDto>.Validation("Seçilen klinik bulunamadı.");
        }

        entity.ClinicId = dto.ClinicId;
        entity.Name = dto.Name.Trim();
        entity.Description = dto.Description?.Trim();
        entity.DurationMinutes = dto.DurationMinutes;
        entity.Price = dto.Price;
        entity.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();

        var updatedDto = ServiceHelpers.ToClinicServiceDto(entity);
        updatedDto.ClinicName = clinic.Name;
        return ServiceResult<ClinicServiceDto>.Ok(updatedDto, "Hizmet bilgileri güncellendi.");
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var entity = await _context.ClinicServices.FirstOrDefaultAsync(cs => cs.Id == id);
        if (entity is null)
        {
            return ServiceResult.NotFound("Silinecek hizmet bulunamadı.");
        }

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.ClinicServiceId == id);
        if (hasAppointments)
        {
            return ServiceResult.Conflict("Bu hizmetle ilişkili randevular bulunduğu için silinemez; pasife alabilirsiniz.");
        }

        _context.ClinicServices.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Hizmet silindi.");
    }
}
