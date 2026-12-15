using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Web.Data;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Entities;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Services.Implementations;

/// <summary>
/// Randevu müsaitlik motoru, çakışma kontrolü, snapshot ücret/süre koruması ve
/// rol bazlı durum geçişlerini tek doğruluk kaynağı olarak yönetir.
/// </summary>
public class AppointmentService : IAppointmentService
{
    private static readonly TimeSpan SlotStep = TimeSpan.FromMinutes(15);
    private readonly ApplicationDbContext _context;

    public AppointmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<List<AvailableVeterinarianSlotsDto>>> GetAvailableSlotsAsync(
        int clinicServiceId,
        DateTime date,
        int? veterinarianId = null)
    {
        var targetDate = date.Date;
        if (targetDate < DateTime.Today)
        {
            return ServiceResult<List<AvailableVeterinarianSlotsDto>>.Validation("Geçmiş bir tarih için uygun randevu saati sorgulanamaz.");
        }

        var service = await _context.ClinicServices
            .AsNoTracking()
            .Include(cs => cs.Clinic)
            .FirstOrDefaultAsync(cs => cs.Id == clinicServiceId);

        if (service is null || !service.IsActive || service.Clinic is null || !service.Clinic.IsActive)
        {
            return ServiceResult<List<AvailableVeterinarianSlotsDto>>.NotFound("Seçilen hizmet veya bağlı olduğu klinik aktif değil.");
        }

        var vetsQuery = _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .Where(v =>
                v.IsActive &&
                v.ClinicId == service.ClinicId &&
                v.VeterinarianServices.Any(vs => vs.ClinicServiceId == service.Id));

        if (veterinarianId.HasValue)
        {
            vetsQuery = vetsQuery.Where(v => v.Id == veterinarianId.Value);
        }

        var vets = await vetsQuery.OrderBy(v => v.FullName).ToListAsync();
        if (veterinarianId.HasValue && vets.Count == 0)
        {
            return ServiceResult<List<AvailableVeterinarianSlotsDto>>.Validation("Seçilen veteriner hekim bu hizmeti vermiyor veya aktif değil.");
        }

        var vetIds = vets.Select(v => v.Id).ToList();
        var existingAppointments = await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                vetIds.Contains(a.VeterinarianId) &&
                a.AppointmentDate == targetDate &&
                a.Status != AppointmentStatus.Reddedildi &&
                a.Status != AppointmentStatus.IptalEdildi)
            .ToListAsync();

        var existingBlockedSlots = await _context.VeterinarianBlockedSlots
            .AsNoTracking()
            .Where(b => vetIds.Contains(b.VeterinarianId) && b.BlockedDate == targetDate)
            .ToListAsync();

        var result = new List<AvailableVeterinarianSlotsDto>();
        foreach (var vet in vets)
        {
            var vetAppts = existingAppointments
                .Where(a => a.VeterinarianId == vet.Id)
                .OrderBy(a => a.StartTime)
                .ToList();

            var vetBlocks = existingBlockedSlots
                .Where(b => b.VeterinarianId == vet.Id)
                .OrderBy(b => b.StartTime)
                .ToList();

            var (allSlots, freeSlots, hoursSummary) = ComputeDaySlotsForVet(
                vet, service.Clinic, service.DurationMinutes, targetDate, vetAppts, vetBlocks);

            result.Add(new AvailableVeterinarianSlotsDto
            {
                VeterinarianId = vet.Id,
                VeterinarianName = vet.FullName,
                Specialty = vet.Specialty,
                ClinicId = service.Clinic.Id,
                ClinicName = service.Clinic.Name,
                Date = targetDate,
                ServiceDurationMinutes = service.DurationMinutes,
                ServicePrice = service.Price,
                WorkingHoursSummary = hoursSummary,
                AvailableSlots = freeSlots,
                AllSlots = allSlots
            });
        }

        return ServiceResult<List<AvailableVeterinarianSlotsDto>>.Ok(result);
    }

    public async Task<List<AppointmentDto>> GetForUserAsync(
        string userId,
        IReadOnlyCollection<string> roles,
        AppointmentFilterDto? filter = null)
    {
        var query = BuildAppointmentReadQuery();

        if (ServiceHelpers.IsAdmin(roles))
        {
            // Admin tüm randevuları görebilir
        }
        else if (ServiceHelpers.IsVeterinarian(roles))
        {
            query = query.Where(a => a.Veterinarian != null && a.Veterinarian.UserId == userId);
        }
        else
        {
            query = query.Where(a => a.Pet != null && a.Pet.OwnerId == userId);
        }

        if (filter is not null)
        {
            if (filter.FromDate.HasValue)
            {
                var from = filter.FromDate.Value.Date;
                query = query.Where(a => a.AppointmentDate >= from);
            }
            if (filter.ToDate.HasValue)
            {
                var to = filter.ToDate.Value.Date;
                query = query.Where(a => a.AppointmentDate <= to);
            }
            if (filter.ClinicId.HasValue)
            {
                query = query.Where(a => a.ClinicId == filter.ClinicId.Value);
            }
            if (filter.VeterinarianId.HasValue)
            {
                query = query.Where(a => a.VeterinarianId == filter.VeterinarianId.Value);
            }
            if (filter.ClinicServiceId.HasValue)
            {
                query = query.Where(a => a.ClinicServiceId == filter.ClinicServiceId.Value);
            }
            if (filter.Status.HasValue)
            {
                query = query.Where(a => a.Status == filter.Status.Value);
            }
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var term = filter.SearchTerm.Trim().ToLower();
                query = query.Where(a =>
                    a.Pet!.Name.ToLower().Contains(term) ||
                    a.Veterinarian!.FullName.ToLower().Contains(term) ||
                    a.ClinicService!.Name.ToLower().Contains(term) ||
                    a.Pet.Owner!.FullName.ToLower().Contains(term));
            }
        }

        var list = await query.ToListAsync();
        return list
            .OrderByDescending(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime)
            .Select(ServiceHelpers.ToAppointmentDto)
            .ToList();
    }

    public async Task<ServiceResult<AppointmentDto>> GetByIdForUserAsync(
        int appointmentId,
        string userId,
        IReadOnlyCollection<string> roles)
    {
        var appt = await BuildAppointmentReadQuery()
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appt is null)
        {
            return ServiceResult<AppointmentDto>.NotFound("Randevu bulunamadı.");
        }

        if (!CanViewAppointment(appt, userId, roles))
        {
            return ServiceResult<AppointmentDto>.Forbidden("Başka bir kullanıcıya ait randevuyu görüntüleyemezsiniz.");
        }

        return ServiceResult<AppointmentDto>.Ok(ServiceHelpers.ToAppointmentDto(appt));
    }

    public async Task<ServiceResult<AppointmentCreateResultDto>> CreateAsync(
        AppointmentCreateDto dto,
        string userId,
        IReadOnlyCollection<string> roles,
        string? ownerUserIdOverride = null)
    {
        var targetDate = dto.AppointmentDate.Date;
        if (targetDate < DateTime.Today)
        {
            return ServiceResult<AppointmentCreateResultDto>.Validation("Geçmiş bir tarihe randevu oluşturulamaz.");
        }

        if (targetDate == DateTime.Today && dto.StartTime <= DateTime.Now.TimeOfDay)
        {
            return ServiceResult<AppointmentCreateResultDto>.Validation("Bugün için geçmiş bir saate randevu oluşturulamaz.");
        }

        // 1. Evcil hayvan ve IDOR sahiplik kontrolü
        var pet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == dto.PetId);
        if (pet is null)
        {
            return ServiceResult<AppointmentCreateResultDto>.NotFound("Seçilen evcil hayvan bulunamadı.");
        }

        var isAdmin = ServiceHelpers.IsAdmin(roles);
        var effectiveOwnerId = isAdmin && !string.IsNullOrWhiteSpace(ownerUserIdOverride)
            ? ownerUserIdOverride
            : userId;

        if (!isAdmin && pet.OwnerId != effectiveOwnerId)
        {
            return ServiceResult<AppointmentCreateResultDto>.Forbidden("Başka bir üyeye ait evcil hayvan için randevu alamazsınız.");
        }

        // 2. Hizmet ve klinik kontrolü
        var service = await _context.ClinicServices
            .AsNoTracking()
            .Include(cs => cs.Clinic)
            .FirstOrDefaultAsync(cs => cs.Id == dto.ClinicServiceId);

        if (service is null || !service.IsActive || service.Clinic is null || !service.Clinic.IsActive)
        {
            return ServiceResult<AppointmentCreateResultDto>.Validation("Seçilen hizmet veya klinik aktif değil.");
        }

        // 3. Veteriner hekim, aynı klinik ve uzmanlık/hizmet yetkisi kontrolü
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Availabilities)
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == dto.VeterinarianId);

        if (vet is null || !vet.IsActive)
        {
            return ServiceResult<AppointmentCreateResultDto>.Validation("Seçilen veteriner hekim bulunamadı veya aktif değil.");
        }

        if (vet.ClinicId != service.ClinicId)
        {
            return ServiceResult<AppointmentCreateResultDto>.Validation("Seçilen veteriner hekim, bu hizmeti sunan klinikte görev yapmamaktadır.");
        }

        if (!vet.VeterinarianServices.Any(vs => vs.ClinicServiceId == service.Id))
        {
            return ServiceResult<AppointmentCreateResultDto>.Validation("Seçilen veteriner hekimin bu hizmeti verme yetkisi tanımlı değildir.");
        }

        // 4. Randevu bitiş saati = Başlangıç + Hizmet Süresi (dakika)
        var startTime = dto.StartTime;
        var endTime = startTime + TimeSpan.FromMinutes(service.DurationMinutes);

        if (endTime > TimeSpan.FromDays(1))
        {
            return ServiceResult<AppointmentCreateResultDto>.Validation("Randevu bitiş saati gün sınırını aşmaktadır.");
        }

        // 5. Klinik çalışma saatleri kontrolü
        if (startTime < service.Clinic.OpeningTime || endTime > service.Clinic.ClosingTime)
        {
            return await BuildConflictWithSuggestionsAsync(
                vet, service, targetDate,
                $"Seçilen saat aralığı ({startTime:hh\\:mm}-{endTime:hh\\:mm}) kliniğin çalışma saatleri ({service.Clinic.OpeningTime:hh\\:mm}-{service.Clinic.ClosingTime:hh\\:mm}) dışındadır.",
                ServiceErrorType.Validation);
        }

        // 6. Hekimin o güne ait tanımlı müsaitlik saatleri ve rutin öğle arası kontrolü
        var dayAvailabilities = vet.Availabilities
            .Where(a => a.DayOfWeek == targetDate.DayOfWeek && a.IsAvailable)
            .ToList();

        var matchingWindow = dayAvailabilities
            .FirstOrDefault(a => startTime >= a.StartTime && endTime <= a.EndTime);

        if (matchingWindow is null)
        {
            return await BuildConflictWithSuggestionsAsync(
                vet, service, targetDate,
                $"{vet.FullName} seçilen günde ({startTime:hh\\:mm}-{endTime:hh\\:mm}) müsaitlik takvimi dışında kalmaktadır.",
                ServiceErrorType.Conflict);
        }

        if (matchingWindow.BreakStartTime.HasValue &&
            matchingWindow.BreakEndTime.HasValue &&
            ServiceHelpers.IntervalsOverlap(startTime, endTime, matchingWindow.BreakStartTime.Value, matchingWindow.BreakEndTime.Value))
        {
            return await BuildConflictWithSuggestionsAsync(
                vet, service, targetDate,
                $"{vet.FullName} için {matchingWindow.BreakStartTime:hh\\:mm}-{matchingWindow.BreakEndTime:hh\\:mm} aralığı öğle arası olduğu için {startTime:hh\\:mm}-{endTime:hh\\:mm} ({service.DurationMinutes} dk) aralığına randevu oluşturulamaz.",
                ServiceErrorType.Conflict);
        }

        // 6b. Hekimin o tarihe özel tanımladığı saatlik bloklama / izin istisnası kontrolü
        var vetBlockedSlots = await _context.VeterinarianBlockedSlots
            .AsNoTracking()
            .Where(b => b.VeterinarianId == vet.Id && b.BlockedDate == targetDate)
            .ToListAsync();

        var overlappingBlock = vetBlockedSlots
            .OrderBy(b => b.StartTime)
            .FirstOrDefault(b => ServiceHelpers.IntervalsOverlap(b.StartTime, b.EndTime, startTime, endTime));

        if (overlappingBlock is not null)
        {
            var reasonNote = string.IsNullOrWhiteSpace(overlappingBlock.Reason) ? string.Empty : $" ({overlappingBlock.Reason})";
            return await BuildConflictWithSuggestionsAsync(
                vet, service, targetDate,
                $"{vet.FullName} {targetDate:dd.MM.yyyy} tarihinde {overlappingBlock.StartTime:hh\\:mm}-{overlappingBlock.EndTime:hh\\:mm} aralığında müsait değildir{reasonNote}; {startTime:hh\\:mm}-{endTime:hh\\:mm} ({service.DurationMinutes} dk) aralığı bu kapalı alana çakışmaktadır.",
                ServiceErrorType.Conflict,
                cachedVetBlocks: vetBlockedSlots);
        }

        // 7. Hekimin mevcut aktif randevuları ile çakışma kontrolü (Reddedildi ve IptalEdildi hariç)
        var vetExistingAppts = await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.VeterinarianId == vet.Id &&
                a.AppointmentDate == targetDate &&
                a.Status != AppointmentStatus.Reddedildi &&
                a.Status != AppointmentStatus.IptalEdildi)
            .ToListAsync();

        var overlappingVetAppt = vetExistingAppts
            .FirstOrDefault(a => ServiceHelpers.IntervalsOverlap(a.StartTime, a.EndTime, startTime, endTime));

        if (overlappingVetAppt is not null)
        {
            return await BuildConflictWithSuggestionsAsync(
                vet, service, targetDate,
                $"{vet.FullName} için {overlappingVetAppt.StartTime:hh\\:mm}-{overlappingVetAppt.EndTime:hh\\:mm} aralığında başka bir randevu bulunduğu için {startTime:hh\\:mm}-{endTime:hh\\:mm} ({service.DurationMinutes} dk) aralığı çakışmaktadır.",
                ServiceErrorType.Conflict,
                vetExistingAppts,
                vetBlockedSlots);
        }

        // 8. Aynı evcil hayvanın aynı saatte başka bir randevusu olmamasını sağla
        var petExistingAppts = await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.PetId == pet.Id &&
                a.AppointmentDate == targetDate &&
                a.Status != AppointmentStatus.Reddedildi &&
                a.Status != AppointmentStatus.IptalEdildi)
            .ToListAsync();

        var overlappingPetAppt = petExistingAppts
            .FirstOrDefault(a => ServiceHelpers.IntervalsOverlap(a.StartTime, a.EndTime, startTime, endTime));

        if (overlappingPetAppt is not null)
        {
            return ServiceResult<AppointmentCreateResultDto>.Conflict(
                $"{pet.Name} için aynı saat aralığında ({overlappingPetAppt.StartTime:hh\\:mm}-{overlappingPetAppt.EndTime:hh\\:mm}) zaten bir randevu bulunmaktadır.");
        }

        // 9. Randevu kaydını snapshot süresi ve ücretiyle oluştur (başlangıç durumu: Bekliyor)
        var appointment = new Appointment
        {
            ClinicId = service.ClinicId,
            PetId = pet.Id,
            VeterinarianId = vet.Id,
            ClinicServiceId = service.Id,
            AppointmentDate = targetDate,
            StartTime = startTime,
            EndTime = endTime,
            DurationMinutesSnapshot = service.DurationMinutes,
            PriceSnapshot = service.Price,
            Status = AppointmentStatus.Bekliyor,
            Notes = dto.Notes?.Trim()
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var created = await GetByIdForUserAsync(appointment.Id, userId, roles);
        return ServiceResult<AppointmentCreateResultDto>.Ok(
            new AppointmentCreateResultDto { Appointment = created.Data },
            "Randevu talebiniz 'Bekliyor' durumunda oluşturuldu.");
    }

    public async Task<ServiceResult<AppointmentDto>> UpdateStatusAsync(
        int appointmentId,
        AppointmentStatus newStatus,
        string userId,
        IReadOnlyCollection<string> roles)
    {
        var appt = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appt is null)
        {
            return ServiceResult<AppointmentDto>.NotFound("Randevu bulunamadı.");
        }

        var isAdmin = ServiceHelpers.IsAdmin(roles);
        var isVet = ServiceHelpers.IsVeterinarian(roles);

        // Rol ve IDOR yetki kontrolleri
        if (isAdmin)
        {
            // Admin tüm randevularda geçiş kurallarına uygun değişiklik yapabilir
        }
        else if (isVet)
        {
            if (appt.Veterinarian?.UserId != userId)
            {
                return ServiceResult<AppointmentDto>.Forbidden("Yalnızca kendinize atanmış randevuların durumunu güncelleyebilirsiniz.");
            }
        }
        else
        {
            if (appt.Pet?.OwnerId != userId)
            {
                return ServiceResult<AppointmentDto>.Forbidden("Başka bir üyeye ait randevuyu güncelleyemezsiniz.");
            }

            if (newStatus != AppointmentStatus.IptalEdildi)
            {
                return ServiceResult<AppointmentDto>.Forbidden("Üye yalnızca kendi randevusunu iptal edebilir; onaylama/reddetme yetkisi yoktur.");
            }
        }

        // Durum makinesi geçiş kuralları
        if (appt.Status == AppointmentStatus.Tamamlandi)
        {
            return ServiceResult<AppointmentDto>.Validation("Tamamlanmış bir randevunun durumu değiştirilemez.");
        }

        if (appt.Status is AppointmentStatus.Reddedildi or AppointmentStatus.IptalEdildi)
        {
            return ServiceResult<AppointmentDto>.Validation("Reddedilmiş veya iptal edilmiş bir randevunun durumu değiştirilemez.");
        }

        var validTransition = (appt.Status, newStatus) switch
        {
            (AppointmentStatus.Bekliyor, AppointmentStatus.Onaylandi) => true,
            (AppointmentStatus.Bekliyor, AppointmentStatus.Reddedildi) => true,
            (AppointmentStatus.Bekliyor, AppointmentStatus.IptalEdildi) => true,
            (AppointmentStatus.Onaylandi, AppointmentStatus.Tamamlandi) => true,
            (AppointmentStatus.Onaylandi, AppointmentStatus.Reddedildi) => true,
            (AppointmentStatus.Onaylandi, AppointmentStatus.IptalEdildi) => true,
            _ => false
        };

        if (!validTransition)
        {
            return ServiceResult<AppointmentDto>.Validation($"{appt.Status} durumundaki bir randevu {newStatus} durumuna geçirilemez.");
        }

        if (newStatus == AppointmentStatus.Tamamlandi && appt.AppointmentDate.Date > DateTime.Today)
        {
            return ServiceResult<AppointmentDto>.Validation("İleri tarihli bir randevu, randevu günü gelmeden 'Tamamlandı' olarak işaretlenemez.");
        }

        if (!isAdmin && !isVet && newStatus == AppointmentStatus.IptalEdildi)
        {
            var scheduledStart = appt.AppointmentDate.Date + appt.StartTime;
            if (scheduledStart <= DateTime.Now)
            {
                return ServiceResult<AppointmentDto>.Validation("Başlangıç saati geçmiş bir randevu iptal edilemez.");
            }
        }

        appt.Status = newStatus;
        await _context.SaveChangesAsync();

        var updated = await GetByIdForUserAsync(appt.Id, userId, roles);
        return ServiceResult<AppointmentDto>.Ok(updated.Data!, $"Randevu durumu '{updated.Data!.StatusLabel}' olarak güncellendi.");
    }

    public async Task<ServiceResult> DeleteAsync(
        int appointmentId,
        string userId,
        IReadOnlyCollection<string> roles)
    {
        var appt = await _context.Appointments
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appt is null)
        {
            return ServiceResult.NotFound("Silinecek randevu bulunamadı.");
        }

        if (!ServiceHelpers.IsAdmin(roles))
        {
            return ServiceResult.Forbidden("Randevu kaydını kalıcı olarak silme yetkisi yalnızca Admin rolüne aittir; üyeler randevuyu iptal edebilir.");
        }

        if (appt.ExaminationNote is not null)
        {
            return ServiceResult.Conflict("Muayene notu girilmiş bir randevu kalıcı olarak silinemez.");
        }

        _context.Appointments.Remove(appt);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Randevu kaydı silindi.");
    }

    private IQueryable<Appointment> BuildAppointmentReadQuery() =>
        _context.Appointments
            .AsNoTracking()
            .Include(a => a.Clinic)
            .Include(a => a.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.ClinicService)
            .Include(a => a.ExaminationNote)
                .ThenInclude(en => en!.Veterinarian);

    private static bool CanViewAppointment(Appointment appt, string userId, IReadOnlyCollection<string> roles)
    {
        if (ServiceHelpers.IsAdmin(roles)) return true;
        if (ServiceHelpers.IsVeterinarian(roles)) return appt.Veterinarian?.UserId == userId;
        return appt.Pet?.OwnerId == userId;
    }

    private async Task<ServiceResult<AppointmentCreateResultDto>> BuildConflictWithSuggestionsAsync(
        Veterinarian vet,
        ClinicService service,
        DateTime targetDate,
        string message,
        ServiceErrorType errorType,
        List<Appointment>? cachedVetAppts = null,
        List<VeterinarianBlockedSlot>? cachedVetBlocks = null)
    {
        var appts = cachedVetAppts ?? await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.VeterinarianId == vet.Id &&
                a.AppointmentDate == targetDate &&
                a.Status != AppointmentStatus.Reddedildi &&
                a.Status != AppointmentStatus.IptalEdildi)
            .ToListAsync();

        var blocks = cachedVetBlocks ?? await _context.VeterinarianBlockedSlots
            .AsNoTracking()
            .Where(b => b.VeterinarianId == vet.Id && b.BlockedDate == targetDate)
            .ToListAsync();

        var (_, suggestions, _) = ComputeDaySlotsForVet(vet, service.Clinic!, service.DurationMinutes, targetDate, appts, blocks);
        var suggestionText = suggestions.Count > 0
            ? $" Aynı gün için uygun alternatif saatler: {string.Join(", ", suggestions.Take(5).Select(s => s.DisplayText))}."
            : " Bu tarih için ilgili hekimde başka boş saat bulunmamaktadır.";

        return ServiceResult<AppointmentCreateResultDto>.Fail(
            errorType,
            message + suggestionText,
            new AppointmentCreateResultDto { SuggestedSlots = suggestions });
    }

    /// <summary>
    /// Hekimin o günkü çalışma aralığındaki tüm slotları (müsait, dolu, öğle arası, özel izinli, süre taşması ve geçmiş saat)
    /// tek doğruluk kaynağı olarak üretir. MVC, REST API ve MCP araçları aynı çıktıyı kullanır.
    /// </summary>
    private static (List<TimeSlotDto> AllSlots, List<TimeSlotDto> FreeSlots, string WorkingHoursSummary) ComputeDaySlotsForVet(
        Veterinarian vet,
        Clinic clinic,
        int durationMinutes,
        DateTime targetDate,
        List<Appointment> existingAppts,
        List<VeterinarianBlockedSlot> blockedSlots)
    {
        var duration = TimeSpan.FromMinutes(durationMinutes);
        var nowTime = DateTime.Now.TimeOfDay;
        var isToday = targetDate.Date == DateTime.Today;

        var dayWindows = vet.Availabilities
            .Where(a => a.DayOfWeek == targetDate.DayOfWeek && a.IsAvailable)
            .OrderBy(a => a.StartTime)
            .ToList();

        if (dayWindows.Count == 0)
        {
            return ([], [], "Bu günde çalışma takvimi kapalı");
        }

        var summaryParts = dayWindows.Select(w =>
            w.BreakStartTime.HasValue && w.BreakEndTime.HasValue
                ? $"{w.StartTime:hh\\:mm} - {w.EndTime:hh\\:mm} (Öğle Arası: {w.BreakStartTime:hh\\:mm} - {w.BreakEndTime:hh\\:mm})"
                : $"{w.StartTime:hh\\:mm} - {w.EndTime:hh\\:mm}");
        var hoursSummary = string.Join(" · ", summaryParts);

        var allSlots = new List<TimeSlotDto>();
        var freeSlots = new List<TimeSlotDto>();

        foreach (var window in dayWindows)
        {
            var effectiveStart = window.StartTime > clinic.OpeningTime ? window.StartTime : clinic.OpeningTime;
            var effectiveEnd = window.EndTime < clinic.ClosingTime ? window.EndTime : clinic.ClosingTime;
            var hasBreak = window.BreakStartTime.HasValue && window.BreakEndTime.HasValue;
            var breakStart = window.BreakStartTime ?? TimeSpan.Zero;
            var breakEnd = window.BreakEndTime ?? TimeSpan.Zero;

            for (var cursor = effectiveStart; cursor < effectiveEnd; cursor += SlotStep)
            {
                var candidateEnd = cursor + duration;

                // 1. Bugün için geride kalmış saat
                if (isToday && cursor <= nowTime)
                {
                    allSlots.Add(new TimeSlotDto
                    {
                        StartTime = cursor,
                        EndTime = candidateEnd,
                        IsAvailable = false,
                        StatusCode = "PastTime",
                        StatusLabel = "Saat Geçti",
                        UnavailableReason = "Bu başlangıç saati geride kaldığı için seçilemez."
                    });
                    continue;
                }

                // 2. Doğrudan başka bir randevunun içinde kalan saat
                var directAppt = existingAppts.FirstOrDefault(a => cursor >= a.StartTime && cursor < a.EndTime);
                if (directAppt is not null)
                {
                    allSlots.Add(new TimeSlotDto
                    {
                        StartTime = cursor,
                        EndTime = candidateEnd,
                        IsAvailable = false,
                        StatusCode = "Booked",
                        StatusLabel = "Dolu",
                        UnavailableReason = $"Bu saat dolu ({directAppt.StartTime:hh\\:mm} - {directAppt.EndTime:hh\\:mm} aralığında başka bir randevu bulunuyor)."
                    });
                    continue;
                }

                // 3. Doğrudan öğle arası içinde kalan saat
                if (hasBreak && cursor >= breakStart && cursor < breakEnd)
                {
                    allSlots.Add(new TimeSlotDto
                    {
                        StartTime = cursor,
                        EndTime = candidateEnd,
                        IsAvailable = false,
                        StatusCode = "LunchBreak",
                        StatusLabel = "Öğle Arası",
                        UnavailableReason = $"Öğle arası ({breakStart:hh\\:mm} - {breakEnd:hh\\:mm}) saatlerinde randevu alınamaz."
                    });
                    continue;
                }

                // 4. Doğrudan hekimin o tarihe özel kapattığı saat aralığında kalan saat
                var directBlock = blockedSlots.FirstOrDefault(b => cursor >= b.StartTime && cursor < b.EndTime);
                if (directBlock is not null)
                {
                    var blockDetail = string.IsNullOrWhiteSpace(directBlock.Reason)
                        ? string.Empty
                        : $" ({directBlock.Reason})";
                    allSlots.Add(new TimeSlotDto
                    {
                        StartTime = cursor,
                        EndTime = candidateEnd,
                        IsAvailable = false,
                        StatusCode = "VetBlocked",
                        StatusLabel = "Müsait Değil",
                        UnavailableReason = $"Hekim bu aralıkta ({directBlock.StartTime:hh\\:mm} - {directBlock.EndTime:hh\\:mm}) müsait değil{blockDetail}."
                    });
                    continue;
                }

                // 5. Başlangıç açık olsa da hizmet süresinin mesai bitişini aşması
                if (candidateEnd > effectiveEnd)
                {
                    allSlots.Add(new TimeSlotDto
                    {
                        StartTime = cursor,
                        EndTime = candidateEnd,
                        IsAvailable = false,
                        StatusCode = "InsufficientDuration",
                        StatusLabel = "Süre Taşıyor",
                        UnavailableReason = $"Seçilen hizmetin süresi ({durationMinutes} dk) mesai bitiş saatini ({effectiveEnd:hh\\:mm}) aşıyor."
                    });
                    continue;
                }

                // 6. Başlangıç açık olsa da hizmet süresinin öğle arasına taşması
                if (hasBreak && ServiceHelpers.IntervalsOverlap(cursor, candidateEnd, breakStart, breakEnd))
                {
                    allSlots.Add(new TimeSlotDto
                    {
                        StartTime = cursor,
                        EndTime = candidateEnd,
                        IsAvailable = false,
                        StatusCode = "InsufficientDuration",
                        StatusLabel = "Süre Taşıyor",
                        UnavailableReason = $"Seçilen hizmetin süresi ({durationMinutes} dk) {breakStart:hh\\:mm} - {breakEnd:hh\\:mm} öğle arasına taşıyor."
                    });
                    continue;
                }

                // 7. Başlangıç açık olsa da hizmet süresinin hekimin kapalı/izinli bloğuna taşması
                var overflowBlock = blockedSlots.FirstOrDefault(b =>
                    ServiceHelpers.IntervalsOverlap(cursor, candidateEnd, b.StartTime, b.EndTime));
                if (overflowBlock is not null)
                {
                    allSlots.Add(new TimeSlotDto
                    {
                        StartTime = cursor,
                        EndTime = candidateEnd,
                        IsAvailable = false,
                        StatusCode = "InsufficientDuration",
                        StatusLabel = "Süre Taşıyor",
                        UnavailableReason = $"Seçilen hizmetin süresi ({durationMinutes} dk) hekimin kapalı aralığına ({overflowBlock.StartTime:hh\\:mm} - {overflowBlock.EndTime:hh\\:mm}) taşıyor."
                    });
                    continue;
                }

                // 8. Başlangıç açık olsa da hizmet süresinin bir sonraki dolu randevuya taşması
                var overflowAppt = existingAppts.FirstOrDefault(a =>
                    ServiceHelpers.IntervalsOverlap(cursor, candidateEnd, a.StartTime, a.EndTime));
                if (overflowAppt is not null)
                {
                    allSlots.Add(new TimeSlotDto
                    {
                        StartTime = cursor,
                        EndTime = candidateEnd,
                        IsAvailable = false,
                        StatusCode = "InsufficientDuration",
                        StatusLabel = "Süre Taşıyor",
                        UnavailableReason = $"Seçilen hizmetin süresi ({durationMinutes} dk) {overflowAppt.StartTime:hh\\:mm} saatindeki dolu randevuya taşıyor."
                    });
                    continue;
                }

                // 9. Tamamen müsait ve seçilebilir slot
                var freeSlot = new TimeSlotDto
                {
                    StartTime = cursor,
                    EndTime = candidateEnd,
                    IsAvailable = true,
                    StatusCode = "Available",
                    StatusLabel = "Müsait",
                    UnavailableReason = null
                };
                allSlots.Add(freeSlot);
                freeSlots.Add(freeSlot);
            }
        }

        return (allSlots, freeSlots, hoursSummary);
    }
}
