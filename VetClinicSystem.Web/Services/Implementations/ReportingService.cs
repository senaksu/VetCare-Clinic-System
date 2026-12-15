using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Web.Data;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Services.Implementations;

/// <summary>
/// Admin, Veteriner ve Üye panelleri ile REST API için LINQ tabanlı raporlama sorgularını yürütür.
/// </summary>
public class ReportingService : IReportingService
{
    private readonly ApplicationDbContext _context;

    public ReportingService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ClinicReportSummaryDto> GetClinicReportAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? clinicId = null,
        int? serviceId = null)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Include(a => a.Clinic)
            .Include(a => a.ClinicService)
            .AsQueryable();

        if (fromDate.HasValue)
        {
            var from = fromDate.Value.Date;
            query = query.Where(a => a.AppointmentDate >= from);
        }
        if (toDate.HasValue)
        {
            var to = toDate.Value.Date;
            query = query.Where(a => a.AppointmentDate <= to);
        }
        if (clinicId.HasValue)
        {
            query = query.Where(a => a.ClinicId == clinicId.Value);
        }
        if (serviceId.HasValue)
        {
            query = query.Where(a => a.ClinicServiceId == serviceId.Value);
        }

        // SQLite sağlayıcısının decimal Sum kısıtını aşmak için filtrelenmiş satırları çekip bellek içinde topluyoruz
        var appointments = await query.ToListAsync();
        var completed = appointments.Where(a => a.Status == AppointmentStatus.Tamamlandi).ToList();

        var byService = appointments
            .GroupBy(a => new
            {
                a.ClinicServiceId,
                ServiceName = a.ClinicService?.Name ?? "Bilinmeyen Hizmet",
                ClinicName = a.Clinic?.Name ?? string.Empty
            })
            .Select(g => new ServiceRevenueReportDto
            {
                ClinicServiceId = g.Key.ClinicServiceId,
                ServiceName = g.Key.ServiceName,
                ClinicName = g.Key.ClinicName,
                TotalAppointments = g.Count(),
                CompletedAppointments = g.Count(x => x.Status == AppointmentStatus.Tamamlandi),
                ApprovedAppointments = g.Count(x => x.Status == AppointmentStatus.Onaylandi),
                PendingAppointments = g.Count(x => x.Status == AppointmentStatus.Bekliyor),
                TotalRevenue = g.Where(x => x.Status == AppointmentStatus.Tamamlandi).Sum(x => x.PriceSnapshot)
            })
            .OrderByDescending(x => x.TotalRevenue)
            .ThenByDescending(x => x.TotalAppointments)
            .ToList();

        var trCulture = CultureInfo.GetCultureInfo("tr-TR");
        var byMonth = appointments
            .GroupBy(a => new { a.AppointmentDate.Year, a.AppointmentDate.Month })
            .OrderBy(g => g.Key.Year)
            .ThenBy(g => g.Key.Month)
            .Select(g => new MonthlyRevenueDto
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                MonthLabel = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yyyy", trCulture),
                AppointmentCount = g.Count(),
                Revenue = g.Where(x => x.Status == AppointmentStatus.Tamamlandi).Sum(x => x.PriceSnapshot)
            })
            .ToList();

        var bySpecies = await _context.Pets
            .AsNoTracking()
            .GroupBy(p => p.Species)
            .Select(g => new SpeciesDistributionDto
            {
                Species = g.Key,
                PetCount = g.Count()
            })
            .OrderByDescending(s => s.PetCount)
            .ToListAsync();

        return new ClinicReportSummaryDto
        {
            FromDate = fromDate?.Date,
            ToDate = toDate?.Date,
            TotalAppointments = appointments.Count,
            CompletedAppointments = completed.Count,
            TotalRevenue = completed.Sum(a => a.PriceSnapshot),
            ByService = byService,
            ByMonth = byMonth,
            BySpecies = bySpecies
        };
    }

    public async Task<AdminDashboardDto> GetAdminDashboardAsync()
    {
        var today = DateTime.Today;

        var todayAppointments = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Clinic)
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.ClinicService)
            .Where(a => a.AppointmentDate == today)
            .ToListAsync();

        var pendingAppointments = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Clinic)
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.ClinicService)
            .Where(a => a.Status == AppointmentStatus.Bekliyor)
            .ToListAsync();

        return new AdminDashboardDto
        {
            TodayAppointmentCount = todayAppointments.Count,
            PendingAppointmentCount = pendingAppointments.Count,
            TotalPetCount = await _context.Pets.CountAsync(),
            ActiveVeterinarianCount = await _context.Veterinarians.CountAsync(v => v.IsActive),
            TodayAppointments = todayAppointments
                .OrderBy(a => a.StartTime)
                .Select(ServiceHelpers.ToAppointmentDto)
                .ToList(),
            PendingAppointments = pendingAppointments
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .Take(10)
                .Select(ServiceHelpers.ToAppointmentDto)
                .ToList()
        };
    }

    public async Task<ServiceResult<VeterinarianDashboardDto>> GetVeterinarianDashboardAsync(string userId)
    {
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .Include(v => v.BlockedSlots)
            .FirstOrDefaultAsync(v => v.UserId == userId);

        if (vet is null)
        {
            return ServiceResult<VeterinarianDashboardDto>.NotFound("Veteriner hekim profili bulunamadı.");
        }

        var today = DateTime.Today;
        var nowTime = DateTime.Now.TimeOfDay;

        var todayAvail = vet.Availabilities
            .FirstOrDefault(a => a.DayOfWeek == today.DayOfWeek && a.IsAvailable);
        var todayHoursSummary = todayAvail is null
            ? "Bugün çalışma günü değil"
            : todayAvail.BreakStartTime.HasValue && todayAvail.BreakEndTime.HasValue
                ? $"{todayAvail.StartTime:hh\\:mm} - {todayAvail.EndTime:hh\\:mm} · Öğle Arası: {todayAvail.BreakStartTime:hh\\:mm} - {todayAvail.BreakEndTime:hh\\:mm}"
                : $"{todayAvail.StartTime:hh\\:mm} - {todayAvail.EndTime:hh\\:mm}";

        var todayBlocks = vet.BlockedSlots
            .Where(b => b.BlockedDate.Date == today)
            .OrderBy(b => b.StartTime)
            .Select(ServiceHelpers.ToBlockedSlotDto)
            .ToList();

        var myAppointments = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Clinic)
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.ClinicService)
            .Include(a => a.ExaminationNote)
            .Where(a => a.VeterinarianId == vet.Id)
            .ToListAsync();

        var todayAppts = myAppointments
            .Where(a => a.AppointmentDate == today && a.Status != AppointmentStatus.Reddedildi && a.Status != AppointmentStatus.IptalEdildi)
            .OrderBy(a => a.StartTime)
            .Select(ServiceHelpers.ToAppointmentDto)
            .ToList();

        var pendingAppts = myAppointments
            .Where(a => a.Status == AppointmentStatus.Bekliyor)
            .OrderBy(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime)
            .Select(ServiceHelpers.ToAppointmentDto)
            .ToList();

        var nextAppt = myAppointments
            .Where(a =>
                (a.AppointmentDate > today || (a.AppointmentDate == today && a.StartTime >= nowTime)) &&
                (a.Status == AppointmentStatus.Onaylandi || a.Status == AppointmentStatus.Bekliyor))
            .OrderBy(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime)
            .Select(ServiceHelpers.ToAppointmentDto)
            .FirstOrDefault();

        var recentNotes = await _context.ExaminationNotes
            .AsNoTracking()
            .Include(en => en.Veterinarian)
            .Include(en => en.Appointment).ThenInclude(a => a!.ClinicService)
            .Include(en => en.Appointment).ThenInclude(a => a!.Pet).ThenInclude(p => p!.Owner)
            .Where(en => en.VeterinarianId == vet.Id)
            .OrderByDescending(en => en.CreatedAt)
            .Take(5)
            .ToListAsync();

        return ServiceResult<VeterinarianDashboardDto>.Ok(new VeterinarianDashboardDto
        {
            VeterinarianId = vet.Id,
            VeterinarianName = vet.FullName,
            ClinicName = vet.Clinic?.Name ?? string.Empty,
            TodayWorkingHoursSummary = todayHoursSummary,
            TodayAppointmentCount = todayAppts.Count,
            PendingAppointmentCount = pendingAppts.Count,
            NextAppointment = nextAppt,
            TodayAppointments = todayAppts,
            PendingAppointments = pendingAppts,
            TodayBlockedSlots = todayBlocks,
            RecentExaminationNotes = recentNotes.Select(ServiceHelpers.ToExaminationDto).ToList()
        });
    }

    public async Task<MemberDashboardDto> GetMemberDashboardAsync(string userId)
    {
        var today = DateTime.Today;
        var nowTime = DateTime.Now.TimeOfDay;

        var pets = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Where(p => p.OwnerId == userId)
            .OrderBy(p => p.Name)
            .ToListAsync();

        var myAppointments = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Clinic)
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
            .Include(a => a.ClinicService)
            .Where(a => a.Pet != null && a.Pet.OwnerId == userId)
            .ToListAsync();

        var nextAppt = myAppointments
            .Where(a =>
                (a.AppointmentDate > today || (a.AppointmentDate == today && a.StartTime >= nowTime)) &&
                (a.Status == AppointmentStatus.Onaylandi || a.Status == AppointmentStatus.Bekliyor))
            .OrderBy(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime)
            .Select(ServiceHelpers.ToAppointmentDto)
            .FirstOrDefault();

        var vaccinations = await _context.VaccinationRecords
            .AsNoTracking()
            .Include(vr => vr.Pet)
            .Include(vr => vr.Veterinarian)
            .Where(vr => vr.Pet != null && vr.Pet.OwnerId == userId && vr.NextDueDate != null)
            .OrderBy(vr => vr.NextDueDate)
            .ToListAsync();

        var dueAlerts = vaccinations
            .Select(v => ServiceHelpers.ToVaccinationDto(v, today))
            .Where(v => v.DueStatus is VaccinationDueStatus.Gecikti or VaccinationDueStatus.Yaklasiyor)
            .ToList();

        var recentExams = await _context.ExaminationNotes
            .AsNoTracking()
            .Include(en => en.Veterinarian)
            .Include(en => en.Appointment).ThenInclude(a => a!.ClinicService)
            .Include(en => en.Appointment).ThenInclude(a => a!.Pet).ThenInclude(p => p!.Owner)
            .Where(en => en.Appointment != null && en.Appointment.Pet != null && en.Appointment.Pet.OwnerId == userId)
            .OrderByDescending(en => en.CreatedAt)
            .Take(5)
            .ToListAsync();

        return new MemberDashboardDto
        {
            Pets = pets.Select(ServiceHelpers.ToPetDto).ToList(),
            NextAppointment = nextAppt,
            UpcomingOrOverdueVaccinations = dueAlerts,
            RecentExaminations = recentExams.Select(ServiceHelpers.ToExaminationDto).ToList()
        };
    }
}
