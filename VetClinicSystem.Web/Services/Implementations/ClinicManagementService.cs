using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Web.Data;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Entities;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Services.Implementations;

/// <summary>
/// Çoklu veteriner kliniği yönetimi için iş kurallarını ve CRUD operasyonlarını yürütür.
/// </summary>
public class ClinicManagementService : IClinicManagementService
{
    private readonly ApplicationDbContext _context;

    public ClinicManagementService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<ClinicDto>> GetAllAsync(bool activeOnly = false)
    {
        var query = _context.Clinics
            .AsNoTracking()
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .AsQueryable();

        if (activeOnly)
        {
            query = query.Where(c => c.IsActive);
        }

        var clinics = await query.OrderBy(c => c.Name).ToListAsync();
        return clinics.Select(ServiceHelpers.ToClinicDto).ToList();
    }

    public async Task<ServiceResult<ClinicDto>> GetByIdAsync(int id)
    {
        var clinic = await _context.Clinics
            .AsNoTracking()
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .FirstOrDefaultAsync(c => c.Id == id);

        return clinic is null
            ? ServiceResult<ClinicDto>.NotFound("Klinik bulunamadı.")
            : ServiceResult<ClinicDto>.Ok(ServiceHelpers.ToClinicDto(clinic));
    }

    public async Task<ServiceResult<ClinicDto>> CreateAsync(ClinicSaveDto dto)
    {
        if (dto.ClosingTime <= dto.OpeningTime)
        {
            return ServiceResult<ClinicDto>.Validation("Kapanış saati, açılış saatinden sonra olmalıdır.");
        }

        var clinic = new Clinic
        {
            Name = dto.Name.Trim(),
            Address = dto.Address.Trim(),
            Phone = dto.Phone.Trim(),
            OpeningTime = dto.OpeningTime,
            ClosingTime = dto.ClosingTime,
            IsActive = dto.IsActive
        };

        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();

        return ServiceResult<ClinicDto>.Ok(ServiceHelpers.ToClinicDto(clinic), "Klinik başarıyla oluşturuldu.");
    }

    public async Task<ServiceResult<ClinicDto>> UpdateAsync(ClinicSaveDto dto)
    {
        if (dto.ClosingTime <= dto.OpeningTime)
        {
            return ServiceResult<ClinicDto>.Validation("Kapanış saati, açılış saatinden sonra olmalıdır.");
        }

        var clinic = await _context.Clinics
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .FirstOrDefaultAsync(c => c.Id == dto.Id);

        if (clinic is null)
        {
            return ServiceResult<ClinicDto>.NotFound("Güncellenecek klinik bulunamadı.");
        }

        clinic.Name = dto.Name.Trim();
        clinic.Address = dto.Address.Trim();
        clinic.Phone = dto.Phone.Trim();
        clinic.OpeningTime = dto.OpeningTime;
        clinic.ClosingTime = dto.ClosingTime;
        clinic.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();
        return ServiceResult<ClinicDto>.Ok(ServiceHelpers.ToClinicDto(clinic), "Klinik bilgileri güncellendi.");
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var clinic = await _context.Clinics.FirstOrDefaultAsync(c => c.Id == id);
        if (clinic is null)
        {
            return ServiceResult.NotFound("Silinecek klinik bulunamadı.");
        }

        var hasRelations = await _context.ClinicServices.AnyAsync(s => s.ClinicId == id)
            || await _context.Veterinarians.AnyAsync(v => v.ClinicId == id)
            || await _context.Appointments.AnyAsync(a => a.ClinicId == id);

        if (hasRelations)
        {
            return ServiceResult.Conflict("Bu kliniğe bağlı hizmet, veteriner veya randevu kayıtları bulunduğu için silinemez; bunun yerine pasife alabilirsiniz.");
        }

        _context.Clinics.Remove(clinic);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Klinik silindi.");
    }
}
