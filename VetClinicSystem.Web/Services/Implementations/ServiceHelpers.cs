using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Entities;
using VetClinicSystem.Web.Models.Enums;

namespace VetClinicSystem.Web.Services.Implementations;

/// <summary>
/// Servis katmanı içinde paylaşılan DTO dönüştürme, durum hesaplama ve çakışma yardımcı metotlarını içerir.
/// </summary>
internal static class ServiceHelpers
{
    public static bool IsAdmin(IReadOnlyCollection<string> roles) =>
        roles.Contains(UserRoles.Admin);

    public static bool IsVeterinarian(IReadOnlyCollection<string> roles) =>
        roles.Contains(UserRoles.Veteriner);

    /// <summary>
    /// İki yarı-açık zaman aralığının ([s1, e1) ve [s2, e2)) kesişip kesişmediğini kontrol eder.
    /// Bitiş anında başlayan ardışık randevular (örn. 10:00-10:30 ve 10:30-11:00) çakışma sayılmaz.
    /// </summary>
    public static bool IntervalsOverlap(TimeSpan startA, TimeSpan endA, TimeSpan startB, TimeSpan endB) =>
        startA < endB && startB < endA;

    public static string GetTurkishDayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => day.ToString()
    };

    public static VeterinarianBlockedSlotDto ToBlockedSlotDto(VeterinarianBlockedSlot b) => new()
    {
        Id = b.Id,
        VeterinarianId = b.VeterinarianId,
        BlockedDate = b.BlockedDate.Date,
        StartTime = b.StartTime,
        EndTime = b.EndTime,
        Reason = b.Reason
    };

    public static ClinicDto ToClinicDto(Clinic c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        Address = c.Address,
        Phone = c.Phone,
        OpeningTime = c.OpeningTime,
        ClosingTime = c.ClosingTime,
        IsActive = c.IsActive,
        ServiceCount = c.Services.Count,
        VeterinarianCount = c.Veterinarians.Count
    };

    public static ClinicServiceDto ToClinicServiceDto(ClinicService cs) => new()
    {
        Id = cs.Id,
        ClinicId = cs.ClinicId,
        ClinicName = cs.Clinic?.Name ?? string.Empty,
        Name = cs.Name,
        Description = cs.Description,
        DurationMinutes = cs.DurationMinutes,
        Price = cs.Price,
        IsActive = cs.IsActive
    };

    public static VeterinarianDto ToVeterinarianDto(Veterinarian v) => new()
    {
        Id = v.Id,
        UserId = v.UserId,
        Email = v.User?.Email ?? string.Empty,
        ClinicId = v.ClinicId,
        ClinicName = v.Clinic?.Name ?? string.Empty,
        FullName = v.FullName,
        Specialty = v.Specialty,
        Bio = v.Bio,
        PhotoUrl = v.PhotoUrl,
        IsActive = v.IsActive,
        OfferedServices = v.VeterinarianServices
            .Where(vs => vs.ClinicService != null)
            .Select(vs => ToClinicServiceDto(vs.ClinicService!))
            .OrderBy(s => s.Name)
            .ToList(),
        Availabilities = v.Availabilities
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
            .ToList(),
        BlockedSlots = v.BlockedSlots
            .OrderBy(b => b.BlockedDate)
            .ThenBy(b => b.StartTime)
            .Select(ToBlockedSlotDto)
            .ToList()
    };

    public static PetDto ToPetDto(Pet p) => new()
    {
        Id = p.Id,
        OwnerId = p.OwnerId,
        OwnerName = p.Owner?.FullName ?? string.Empty,
        OwnerEmail = p.Owner?.Email ?? string.Empty,
        Name = p.Name,
        Species = p.Species,
        Breed = p.Breed,
        BirthDate = p.BirthDate,
        WeightKg = p.WeightKg,
        PhotoUrl = p.PhotoUrl,
        CreatedAt = p.CreatedAt
    };

    public static VaccinationRecordDto ToVaccinationDto(VaccinationRecord vr, DateTime today)
    {
        var dueStatus = VaccinationDueStatus.Yapildi;
        var relativeText = "Tek doz uygulandı";
        if (vr.NextDueDate.HasValue)
        {
            var due = vr.NextDueDate.Value.Date;
            var diffDays = (due - today.Date).Days;
            if (diffDays < 0)
            {
                dueStatus = VaccinationDueStatus.Gecikti;
                relativeText = $"{Math.Abs(diffDays)} gün gecikti";
            }
            else if (diffDays == 0)
            {
                dueStatus = VaccinationDueStatus.Yaklasiyor;
                relativeText = "Bugün son gün";
            }
            else if (diffDays <= 30)
            {
                dueStatus = VaccinationDueStatus.Yaklasiyor;
                relativeText = $"{diffDays} gün kaldı";
            }
            else
            {
                relativeText = "Koruma güncel";
            }
        }

        return new VaccinationRecordDto
        {
            Id = vr.Id,
            PetId = vr.PetId,
            PetName = vr.Pet?.Name ?? string.Empty,
            VeterinarianId = vr.VeterinarianId,
            VeterinarianName = vr.Veterinarian?.FullName,
            VaccineName = vr.VaccineName,
            AdministeredDate = vr.AdministeredDate,
            NextDueDate = vr.NextDueDate,
            Notes = vr.Notes,
            DueStatus = dueStatus,
            DueRelativeText = relativeText
        };
    }

    public static ExaminationNoteDto ToExaminationDto(ExaminationNote en) => new()
    {
        Id = en.Id,
        AppointmentId = en.AppointmentId,
        VeterinarianId = en.VeterinarianId,
        VeterinarianName = en.Veterinarian?.FullName ?? string.Empty,
        PetId = en.Appointment?.PetId ?? 0,
        PetName = en.Appointment?.Pet?.Name ?? string.Empty,
        OwnerName = en.Appointment?.Pet?.Owner?.FullName ?? string.Empty,
        AppointmentDate = en.Appointment?.AppointmentDate ?? DateTime.MinValue,
        ServiceName = en.Appointment?.ClinicService?.Name ?? string.Empty,
        Diagnosis = en.Diagnosis,
        TreatmentNotes = en.TreatmentNotes,
        CreatedAt = en.CreatedAt,
        UpdatedAt = en.UpdatedAt
    };

    public static AppointmentDto ToAppointmentDto(Appointment a) => new()
    {
        Id = a.Id,
        ClinicId = a.ClinicId,
        ClinicName = a.Clinic?.Name ?? string.Empty,
        PetId = a.PetId,
        PetName = a.Pet?.Name ?? string.Empty,
        PetSpecies = a.Pet?.Species ?? string.Empty,
        OwnerId = a.Pet?.OwnerId ?? string.Empty,
        OwnerName = a.Pet?.Owner?.FullName ?? string.Empty,
        VeterinarianId = a.VeterinarianId,
        VeterinarianName = a.Veterinarian?.FullName ?? string.Empty,
        ClinicServiceId = a.ClinicServiceId,
        ServiceName = a.ClinicService?.Name ?? string.Empty,
        AppointmentDate = a.AppointmentDate,
        StartTime = a.StartTime,
        EndTime = a.EndTime,
        DurationMinutes = a.DurationMinutesSnapshot,
        Price = a.PriceSnapshot,
        Status = a.Status,
        Notes = a.Notes,
        CreatedAt = a.CreatedAt,
        ExaminationNote = a.ExaminationNote != null ? ToExaminationDto(a.ExaminationNote) : null
    };
}
