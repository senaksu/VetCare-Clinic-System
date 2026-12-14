namespace VetClinicSystem.Web.Models.DTOs;

/// <summary>
/// Hizmet türüne göre randevu adedi ve ciro dağılımı DTO'su (API & Raporlama).
/// </summary>
public class ServiceRevenueReportDto
{
    public int ClinicServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public int TotalAppointments { get; set; }
    public int CompletedAppointments { get; set; }
    public int ApprovedAppointments { get; set; }
    public int PendingAppointments { get; set; }
    public decimal TotalRevenue { get; set; }
}

/// <summary>
/// Aylık randevu adedi ve ciro trendi DTO'su.
/// </summary>
public class MonthlyRevenueDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthLabel { get; set; } = string.Empty;
    public int AppointmentCount { get; set; }
    public decimal Revenue { get; set; }
}

/// <summary>
/// Hayvan türü dağılımı DTO'su.
/// </summary>
public class SpeciesDistributionDto
{
    public string Species { get; set; } = string.Empty;
    public int PetCount { get; set; }
}

/// <summary>
/// Admin raporlama ekranı ve REST API özet çıktısı.
/// </summary>
public class ClinicReportSummaryDto
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int TotalAppointments { get; set; }
    public int CompletedAppointments { get; set; }
    public decimal TotalRevenue { get; set; }
    public List<ServiceRevenueReportDto> ByService { get; set; } = [];
    public List<MonthlyRevenueDto> ByMonth { get; set; } = [];
    public List<SpeciesDistributionDto> BySpecies { get; set; } = [];
}

/// <summary>
/// Admin Genel Bakış dashboard özeti.
/// </summary>
public class AdminDashboardDto
{
    public int TodayAppointmentCount { get; set; }
    public int PendingAppointmentCount { get; set; }
    public int TotalPetCount { get; set; }
    public int ActiveVeterinarianCount { get; set; }
    public List<AppointmentDto> TodayAppointments { get; set; } = [];
    public List<AppointmentDto> PendingAppointments { get; set; } = [];
}

/// <summary>
/// Veteriner hekim günlük çalışma özeti.
/// </summary>
public class VeterinarianDashboardDto
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public string TodayWorkingHoursSummary { get; set; } = string.Empty;
    public int TodayAppointmentCount { get; set; }
    public int PendingAppointmentCount { get; set; }
    public AppointmentDto? NextAppointment { get; set; }
    public List<AppointmentDto> TodayAppointments { get; set; } = [];
    public List<AppointmentDto> PendingAppointments { get; set; } = [];
    public List<VeterinarianBlockedSlotDto> TodayBlockedSlots { get; set; } = [];
    public List<ExaminationNoteDto> RecentExaminationNotes { get; set; } = [];
}

/// <summary>
/// Hayvan sahibi (Uye) ana sayfa özeti.
/// </summary>
public class MemberDashboardDto
{
    public List<PetDto> Pets { get; set; } = [];
    public AppointmentDto? NextAppointment { get; set; }
    public List<VaccinationRecordDto> UpcomingOrOverdueVaccinations { get; set; } = [];
    public List<ExaminationNoteDto> RecentExaminations { get; set; } = [];
}
