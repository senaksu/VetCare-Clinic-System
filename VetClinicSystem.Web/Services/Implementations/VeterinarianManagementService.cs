using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Web.Data;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Entities;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Services.Implementations;

/// <summary>
/// Veteriner hekim profilleri, kullanıcı hesabı oluşturma, uzmanlık/hizmet eşleme ve
/// haftalık müsaitlik saatleri yönetimi için iş kurallarını içerir.
/// </summary>
public class VeterinarianManagementService : IVeterinarianManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinarianManagementService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<VeterinarianDto>> GetAllAsync(int? clinicId = null, int? serviceId = null, bool activeOnly = false)
    {
        var query = _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ClinicService)
                    .ThenInclude(cs => cs!.Clinic)
            .Include(v => v.Availabilities)
            .Include(v => v.BlockedSlots)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(v => v.ClinicId == clinicId.Value);
        }

        if (serviceId.HasValue)
        {
            query = query.Where(v => v.VeterinarianServices.Any(vs => vs.ClinicServiceId == serviceId.Value));
        }

        if (activeOnly)
        {
            query = query.Where(v => v.IsActive && v.Clinic != null && v.Clinic.IsActive);
        }

        var list = await query.OrderBy(v => v.FullName).ToListAsync();
        return list.Select(ServiceHelpers.ToVeterinarianDto).ToList();
    }

    public async Task<ServiceResult<VeterinarianDto>> GetByIdAsync(int id)
    {
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ClinicService)
                    .ThenInclude(cs => cs!.Clinic)
            .Include(v => v.Availabilities)
            .Include(v => v.BlockedSlots)
            .FirstOrDefaultAsync(v => v.Id == id);

        return vet is null
            ? ServiceResult<VeterinarianDto>.NotFound("Veteriner hekim bulunamadı.")
            : ServiceResult<VeterinarianDto>.Ok(ServiceHelpers.ToVeterinarianDto(vet));
    }

    public async Task<ServiceResult<VeterinarianDto>> GetByUserIdAsync(string userId)
    {
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ClinicService)
                    .ThenInclude(cs => cs!.Clinic)
            .Include(v => v.Availabilities)
            .Include(v => v.BlockedSlots)
            .FirstOrDefaultAsync(v => v.UserId == userId);

        return vet is null
            ? ServiceResult<VeterinarianDto>.NotFound("Bu kullanıcıya bağlı veteriner hekim profili bulunamadı.")
            : ServiceResult<VeterinarianDto>.Ok(ServiceHelpers.ToVeterinarianDto(vet));
    }

    public async Task<ServiceResult<VeterinarianDto>> CreateAsync(VeterinarianCreateDto dto)
    {
        var clinic = await _context.Clinics.AsNoTracking().FirstOrDefaultAsync(c => c.Id == dto.ClinicId);
        if (clinic is null)
        {
            return ServiceResult<VeterinarianDto>.Validation("Seçilen klinik bulunamadı.");
        }

        // Seçilen hizmetlerin aynı kliniğe ait olduğunu doğrula
        var distinctServiceIds = dto.ServiceIds.Distinct().ToList();
        if (distinctServiceIds.Count > 0)
        {
            var validCount = await _context.ClinicServices
                .CountAsync(cs => distinctServiceIds.Contains(cs.Id) && cs.ClinicId == dto.ClinicId);
            if (validCount != distinctServiceIds.Count)
            {
                return ServiceResult<VeterinarianDto>.Validation("Hekime yalnızca görev yaptığı kliniğe ait hizmetler atanabilir.");
            }
        }

        var normalizedEmail = dto.Email.Trim();
        if (await _userManager.FindByEmailAsync(normalizedEmail) is not null)
        {
            return ServiceResult<VeterinarianDto>.Conflict("Bu e-posta adresi zaten başka bir kullanıcı tarafından kullanılıyor.");
        }

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FullName = dto.FullName.Trim(),
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(user, dto.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join(" ", createResult.Errors.Select(e => e.Description));
            return ServiceResult<VeterinarianDto>.Validation($"Hekim hesabı oluşturulamadı: {errors}");
        }

        await _userManager.AddToRoleAsync(user, UserRoles.Veteriner);

        var vet = new Veterinarian
        {
            UserId = user.Id,
            ClinicId = dto.ClinicId,
            FullName = dto.FullName.Trim(),
            Specialty = dto.Specialty.Trim(),
            Bio = dto.Bio?.Trim(),
            PhotoUrl = dto.PhotoUrl?.Trim(),
            IsActive = dto.IsActive
        };

        foreach (var serviceId in distinctServiceIds)
        {
            vet.VeterinarianServices.Add(new VeterinarianService { ClinicServiceId = serviceId });
        }

        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();

        return await GetByIdAsync(vet.Id);
    }

    public async Task<ServiceResult<VeterinarianDto>> UpdateAsync(VeterinarianUpdateDto dto)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == dto.Id);

        if (vet is null)
        {
            return ServiceResult<VeterinarianDto>.NotFound("Güncellenecek veteriner hekim bulunamadı.");
        }

        if (!await _context.Clinics.AnyAsync(c => c.Id == dto.ClinicId))
        {
            return ServiceResult<VeterinarianDto>.Validation("Seçilen klinik bulunamadı.");
        }

        var distinctServiceIds = dto.ServiceIds.Distinct().ToList();
        if (distinctServiceIds.Count > 0)
        {
            var validCount = await _context.ClinicServices
                .CountAsync(cs => distinctServiceIds.Contains(cs.Id) && cs.ClinicId == dto.ClinicId);
            if (validCount != distinctServiceIds.Count)
            {
                return ServiceResult<VeterinarianDto>.Validation("Hekime yalnızca görev yaptığı kliniğe ait hizmetler atanabilir.");
            }
        }

        vet.ClinicId = dto.ClinicId;
        vet.FullName = dto.FullName.Trim();
        vet.Specialty = dto.Specialty.Trim();
        vet.Bio = dto.Bio?.Trim();
        vet.PhotoUrl = dto.PhotoUrl?.Trim();
        vet.IsActive = dto.IsActive;

        if (vet.User is not null)
        {
            vet.User.FullName = vet.FullName;
        }

        vet.VeterinarianServices.Clear();
        foreach (var serviceId in distinctServiceIds)
        {
            vet.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = vet.Id,
                ClinicServiceId = serviceId
            });
        }

        await _context.SaveChangesAsync();
        return await GetByIdAsync(vet.Id);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var vet = await _context.Veterinarians.FirstOrDefaultAsync(v => v.Id == id);
        if (vet is null)
        {
            return ServiceResult.NotFound("Silinecek veteriner hekim bulunamadı.");
        }

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.VeterinarianId == id);
        if (hasAppointments)
        {
            return ServiceResult.Conflict("Bu hekime ait randevu kayıtları bulunduğu için silinemez; pasife alabilirsiniz.");
        }

        _context.Veterinarians.Remove(vet);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Veteriner hekim silindi.");
    }

    public async Task<ServiceResult<List<VeterinarianAvailabilityDto>>> GetAvailabilitiesAsync(int veterinarianId)
    {
        if (!await _context.Veterinarians.AnyAsync(v => v.Id == veterinarianId))
        {
            return ServiceResult<List<VeterinarianAvailabilityDto>>.NotFound("Veteriner hekim bulunamadı.");
        }

        var items = await _context.VeterinarianAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId)
            .ToListAsync();

        var ordered = items
            .Select(a => new VeterinarianAvailabilityDto
            {
                Id = a.Id,
                VeterinarianId = a.VeterinarianId,
                DayOfWeek = a.DayOfWeek,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                BreakStartTime = a.BreakStartTime,
                BreakEndTime = a.BreakEndTime,
                IsAvailable = a.IsAvailable
            })
            .OrderBy(a => a.DayOfWeek)
            .ThenBy(a => a.StartTime)
            .ToList();

        return ServiceResult<List<VeterinarianAvailabilityDto>>.Ok(ordered);
    }

    public async Task<ServiceResult> SaveAvailabilitiesAsync(
        int veterinarianId,
        List<VeterinarianAvailabilityDto> items,
        string currentUserId,
        bool isAdmin)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        if (vet is null)
        {
            return ServiceResult.NotFound("Veteriner hekim bulunamadı.");
        }

        // IDOR kontrolü: Admin değilse yalnızca hekimin kendisi kendi takvimini güncelleyebilir
        if (!isAdmin && vet.UserId != currentUserId)
        {
            return ServiceResult.Forbidden("Başka bir hekimin çalışma saatlerini değiştiremezsiniz.");
        }

        foreach (var item in items.Where(x => x.IsAvailable))
        {
            var dayLabel = ServiceHelpers.GetTurkishDayName(item.DayOfWeek);
            if (item.EndTime <= item.StartTime)
            {
                return ServiceResult.Validation($"{dayLabel} günü için bitiş saati başlangıç saatinden sonra olmalıdır.");
            }

            if (vet.Clinic != null && (item.StartTime < vet.Clinic.OpeningTime || item.EndTime > vet.Clinic.ClosingTime))
            {
                return ServiceResult.Validation(
                    $"{dayLabel} çalışma aralığı ({item.StartTime:hh\\:mm}-{item.EndTime:hh\\:mm}) kliniğin açık olduğu saatler ({vet.Clinic.OpeningTime:hh\\:mm}-{vet.Clinic.ClosingTime:hh\\:mm}) içinde olmalıdır.");
            }

            if (item.BreakStartTime.HasValue != item.BreakEndTime.HasValue)
            {
                return ServiceResult.Validation($"{dayLabel} günü öğle arası için hem başlangıç hem bitiş saati birlikte girilmelidir.");
            }

            if (item.BreakStartTime.HasValue && item.BreakEndTime.HasValue)
            {
                if (item.BreakEndTime.Value <= item.BreakStartTime.Value)
                {
                    return ServiceResult.Validation($"{dayLabel} günü öğle arası bitiş saati başlangıç saatinden sonra olmalıdır.");
                }

                if (item.BreakStartTime.Value < item.StartTime || item.BreakEndTime.Value > item.EndTime)
                {
                    return ServiceResult.Validation(
                        $"{dayLabel} günü öğle arası ({item.BreakStartTime:hh\\:mm}-{item.BreakEndTime:hh\\:mm}) günlük çalışma aralığı ({item.StartTime:hh\\:mm}-{item.EndTime:hh\\:mm}) içinde olmalıdır.");
                }
            }
        }

        // Aynı gün içinde çakışan müsaitlik aralıklarını engelle
        foreach (var dayGroup in items.Where(x => x.IsAvailable).GroupBy(x => x.DayOfWeek))
        {
            var sorted = dayGroup.OrderBy(x => x.StartTime).ToList();
            for (int i = 1; i < sorted.Count; i++)
            {
                if (ServiceHelpers.IntervalsOverlap(sorted[i - 1].StartTime, sorted[i - 1].EndTime, sorted[i].StartTime, sorted[i].EndTime))
                {
                    return ServiceResult.Validation($"{ServiceHelpers.GetTurkishDayName(dayGroup.Key)} günü için çakışan çalışma aralıkları tanımlanamaz.");
                }
            }
        }

        // İş kuralı: Müsaitlik daraltma, günü kapatma veya öğle arası ekleme işlemi gelecekteki Bekliyor/Onaylandi randevularını dışarıda bırakamaz
        var today = DateTime.Today;
        var nowTime = DateTime.Now.TimeOfDay;
        var upcomingAppointments = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.ClinicService)
            .Where(a =>
                a.VeterinarianId == vet.Id &&
                a.AppointmentDate >= today &&
                (a.Status == AppointmentStatus.Bekliyor || a.Status == AppointmentStatus.Onaylandi))
            .ToListAsync();

        foreach (var appt in upcomingAppointments
                     .Where(a => a.AppointmentDate.Date > today || a.EndTime > nowTime)
                     .OrderBy(a => a.AppointmentDate)
                     .ThenBy(a => a.StartTime))
        {
            var dayLabel = ServiceHelpers.GetTurkishDayName(appt.AppointmentDate.DayOfWeek);
            var activeWindows = items
                .Where(x => x.IsAvailable && x.DayOfWeek == appt.AppointmentDate.DayOfWeek)
                .ToList();

            var fittingWindow = activeWindows
                .FirstOrDefault(w => appt.StartTime >= w.StartTime && appt.EndTime <= w.EndTime);

            if (fittingWindow is null)
            {
                return ServiceResult.Conflict(
                    $"Takvim güncellenemedi: {appt.AppointmentDate:dd.MM.yyyy} ({dayLabel}) {appt.StartTime:hh\\:mm}-{appt.EndTime:hh\\:mm} saatinde {appt.Pet?.Name} ({appt.ClinicService?.Name}) için mevcut bir randevu bulunmaktadır.");
            }

            if (fittingWindow.BreakStartTime.HasValue &&
                fittingWindow.BreakEndTime.HasValue &&
                ServiceHelpers.IntervalsOverlap(appt.StartTime, appt.EndTime, fittingWindow.BreakStartTime.Value, fittingWindow.BreakEndTime.Value))
            {
                return ServiceResult.Conflict(
                    $"Öğle arası kaydedilemedi: {appt.AppointmentDate:dd.MM.yyyy} ({dayLabel}) {appt.StartTime:hh\\:mm}-{appt.EndTime:hh\\:mm} saatindeki mevcut randevu ({appt.Pet?.Name}), tanımlanan öğle arası ({fittingWindow.BreakStartTime:hh\\:mm}-{fittingWindow.BreakEndTime:hh\\:mm}) ile çakışmaktadır.");
            }
        }

        vet.Availabilities.Clear();
        foreach (var item in items)
        {
            vet.Availabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = vet.Id,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime,
                BreakStartTime = item.IsAvailable ? item.BreakStartTime : null,
                BreakEndTime = item.IsAvailable ? item.BreakEndTime : null,
                IsAvailable = item.IsAvailable
            });
        }

        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Hekim çalışma saatleri ve öğle arası düzeni kaydedildi.");
    }

    public async Task<ServiceResult<List<VeterinarianBlockedSlotDto>>> GetBlockedSlotsAsync(int veterinarianId, bool upcomingOnly = true)
    {
        if (!await _context.Veterinarians.AnyAsync(v => v.Id == veterinarianId))
        {
            return ServiceResult<List<VeterinarianBlockedSlotDto>>.NotFound("Veteriner hekim bulunamadı.");
        }

        var query = _context.VeterinarianBlockedSlots
            .AsNoTracking()
            .Where(b => b.VeterinarianId == veterinarianId);

        if (upcomingOnly)
        {
            var today = DateTime.Today;
            query = query.Where(b => b.BlockedDate >= today);
        }

        var list = await query.ToListAsync();
        var ordered = list
            .OrderBy(b => b.BlockedDate)
            .ThenBy(b => b.StartTime)
            .Select(ServiceHelpers.ToBlockedSlotDto)
            .ToList();

        return ServiceResult<List<VeterinarianBlockedSlotDto>>.Ok(ordered);
    }

    public async Task<ServiceResult<VeterinarianBlockedSlotDto>> AddBlockedSlotAsync(
        VeterinarianBlockedSlotCreateDto dto,
        string currentUserId,
        bool isAdmin)
    {
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.BlockedSlots)
            .FirstOrDefaultAsync(v => v.Id == dto.VeterinarianId);

        if (vet is null)
        {
            return ServiceResult<VeterinarianBlockedSlotDto>.NotFound("Veteriner hekim bulunamadı.");
        }

        if (!isAdmin && vet.UserId != currentUserId)
        {
            return ServiceResult<VeterinarianBlockedSlotDto>.Forbidden("Başka bir hekim adına saat bloklaması ekleyemezsiniz.");
        }

        var targetDate = dto.BlockedDate.Date;
        if (targetDate < DateTime.Today)
        {
            return ServiceResult<VeterinarianBlockedSlotDto>.Validation("Geçmiş bir tarih için saat bloklaması eklenemez.");
        }

        if (dto.EndTime <= dto.StartTime)
        {
            return ServiceResult<VeterinarianBlockedSlotDto>.Validation("Bloklama bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        if (vet.Clinic is not null && (dto.StartTime < vet.Clinic.OpeningTime || dto.EndTime > vet.Clinic.ClosingTime))
        {
            return ServiceResult<VeterinarianBlockedSlotDto>.Validation(
                $"Bloklama aralığı ({dto.StartTime:hh\\:mm}-{dto.EndTime:hh\\:mm}) kliniğin çalışma saatleri ({vet.Clinic.OpeningTime:hh\\:mm}-{vet.Clinic.ClosingTime:hh\\:mm}) içinde olmalıdır.");
        }

        // Aynı tarihte çakışan başka bir istisna bloğu var mı?
        var sameDayBlocks = vet.BlockedSlots.Where(b => b.BlockedDate.Date == targetDate).ToList();
        var overlappingBlock = sameDayBlocks
            .FirstOrDefault(b => ServiceHelpers.IntervalsOverlap(b.StartTime, b.EndTime, dto.StartTime, dto.EndTime));
        if (overlappingBlock is not null)
        {
            return ServiceResult<VeterinarianBlockedSlotDto>.Conflict(
                $"{targetDate:dd.MM.yyyy} tarihinde {overlappingBlock.StartTime:hh\\:mm}-{overlappingBlock.EndTime:hh\\:mm} aralığında zaten tanımlı bir kapalı saat bloğu bulunuyor.");
        }

        // İş kuralı: Eklenen blok mevcut bir Bekliyor / Onaylandi randevusuyla çakışıyorsa kaydetmeyi engelle ve çakışan randevuyu bildir
        var sameDayAppts = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.ClinicService)
            .Where(a =>
                a.VeterinarianId == vet.Id &&
                a.AppointmentDate == targetDate &&
                (a.Status == AppointmentStatus.Bekliyor || a.Status == AppointmentStatus.Onaylandi))
            .ToListAsync();

        var conflictingAppt = sameDayAppts
            .OrderBy(a => a.StartTime)
            .FirstOrDefault(a => ServiceHelpers.IntervalsOverlap(a.StartTime, a.EndTime, dto.StartTime, dto.EndTime));

        if (conflictingAppt is not null)
        {
            return ServiceResult<VeterinarianBlockedSlotDto>.Conflict(
                $"Saat bloğu eklenemedi: {targetDate:dd.MM.yyyy} {conflictingAppt.StartTime:hh\\:mm}-{conflictingAppt.EndTime:hh\\:mm} aralığında {conflictingAppt.Pet?.Name} ({conflictingAppt.ClinicService?.Name}) için aktif bir randevu bulunmaktadır.");
        }

        var entity = new VeterinarianBlockedSlot
        {
            VeterinarianId = vet.Id,
            BlockedDate = targetDate,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Reason = string.IsNullOrWhiteSpace(dto.Reason) ? null : dto.Reason.Trim()
        };

        _context.VeterinarianBlockedSlots.Add(entity);
        await _context.SaveChangesAsync();

        return ServiceResult<VeterinarianBlockedSlotDto>.Ok(
            ServiceHelpers.ToBlockedSlotDto(entity),
            $"{targetDate:dd.MM.yyyy} {dto.StartTime:hh\\:mm}-{dto.EndTime:hh\\:mm} aralığı randevuya kapatıldı.");
    }

    public async Task<ServiceResult> DeleteBlockedSlotAsync(int blockedSlotId, string currentUserId, bool isAdmin)
    {
        var block = await _context.VeterinarianBlockedSlots
            .Include(b => b.Veterinarian)
            .FirstOrDefaultAsync(b => b.Id == blockedSlotId);

        if (block is null)
        {
            return ServiceResult.NotFound("Silinecek kapalı saat bloğu bulunamadı.");
        }

        if (!isAdmin && block.Veterinarian?.UserId != currentUserId)
        {
            return ServiceResult.Forbidden("Başka bir hekime ait kapalı saat bloğunu silemezsiniz.");
        }

        _context.VeterinarianBlockedSlots.Remove(block);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Kapalı saat bloğu kaldırıldı.");
    }
}
