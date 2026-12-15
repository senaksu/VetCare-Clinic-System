using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Web.Data;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Entities;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.Services.Implementations;

/// <summary>
/// Muayene notlarının yalnızca ilgili veteriner hekim tarafından randevu sürecinde girilmesini
/// ve IDOR kurallarına göre görüntülenmesini yönetir.
/// </summary>
public class ExaminationService : IExaminationService
{
    private readonly ApplicationDbContext _context;

    public ExaminationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<ExaminationNoteDto>> GetForUserAsync(
        string userId,
        IReadOnlyCollection<string> roles,
        int? petId = null)
    {
        var query = _context.ExaminationNotes
            .AsNoTracking()
            .Include(en => en.Veterinarian)
            .Include(en => en.Appointment)
                .ThenInclude(a => a!.ClinicService)
            .Include(en => en.Appointment)
                .ThenInclude(a => a!.Pet)
                    .ThenInclude(p => p!.Owner)
            .AsQueryable();

        if (ServiceHelpers.IsAdmin(roles))
        {
            // Admin tüm muayene kayıtlarını görebilir
        }
        else if (ServiceHelpers.IsVeterinarian(roles))
        {
            query = query.Where(en => en.Veterinarian != null && en.Veterinarian.UserId == userId);
        }
        else
        {
            query = query.Where(en => en.Appointment != null && en.Appointment.Pet != null && en.Appointment.Pet.OwnerId == userId);
        }

        if (petId.HasValue)
        {
            query = query.Where(en => en.Appointment != null && en.Appointment.PetId == petId.Value);
        }

        var notes = await query
            .OrderByDescending(en => en.CreatedAt)
            .ToListAsync();

        return notes.Select(ServiceHelpers.ToExaminationDto).ToList();
    }

    public async Task<ServiceResult<ExaminationNoteDto>> GetByAppointmentIdAsync(
        int appointmentId,
        string userId,
        IReadOnlyCollection<string> roles)
    {
        var note = await _context.ExaminationNotes
            .AsNoTracking()
            .Include(en => en.Veterinarian)
            .Include(en => en.Appointment)
                .ThenInclude(a => a!.ClinicService)
            .Include(en => en.Appointment)
                .ThenInclude(a => a!.Pet)
                    .ThenInclude(p => p!.Owner)
            .FirstOrDefaultAsync(en => en.AppointmentId == appointmentId);

        if (note is null)
        {
            return ServiceResult<ExaminationNoteDto>.NotFound("Bu randevuya ait muayene notu bulunamadı.");
        }

        var isOwner = note.Appointment?.Pet?.OwnerId == userId;
        var isAssignedVet = note.Veterinarian?.UserId == userId;
        if (!ServiceHelpers.IsAdmin(roles) && !isOwner && !isAssignedVet)
        {
            return ServiceResult<ExaminationNoteDto>.Forbidden("Bu muayene notunu görüntüleme yetkiniz yok.");
        }

        return ServiceResult<ExaminationNoteDto>.Ok(ServiceHelpers.ToExaminationDto(note));
    }

    public async Task<ServiceResult<ExaminationNoteDto>> SaveNoteAsync(
        ExaminationNoteSaveDto dto,
        string userId,
        IReadOnlyCollection<string> roles)
    {
        var appt = await _context.Appointments
            .Include(a => a.Veterinarian)
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == dto.AppointmentId);

        if (appt is null)
        {
            return ServiceResult<ExaminationNoteDto>.NotFound("Randevu bulunamadı.");
        }

        // İş kuralı: Muayene notu yalnızca randevuya atanmış ilgili Veteriner Hekim tarafından girilebilir
        if (!ServiceHelpers.IsVeterinarian(roles) || appt.Veterinarian?.UserId != userId)
        {
            return ServiceResult<ExaminationNoteDto>.Forbidden("Muayene notu yalnızca randevuyu gerçekleştiren ilgili veteriner hekim tarafından girilebilir.");
        }

        if (appt.Status is not (AppointmentStatus.Onaylandi or AppointmentStatus.Tamamlandi))
        {
            return ServiceResult<ExaminationNoteDto>.Validation("Muayene notu yalnızca 'Onaylandı' veya 'Tamamlandı' durumundaki randevular için girilebilir.");
        }

        if (appt.ExaminationNote is null)
        {
            var note = new ExaminationNote
            {
                AppointmentId = appt.Id,
                VeterinarianId = appt.VeterinarianId,
                Diagnosis = dto.Diagnosis.Trim(),
                TreatmentNotes = dto.TreatmentNotes.Trim()
            };
            _context.ExaminationNotes.Add(note);
        }
        else
        {
            appt.ExaminationNote.Diagnosis = dto.Diagnosis.Trim();
            appt.ExaminationNote.TreatmentNotes = dto.TreatmentNotes.Trim();
            appt.ExaminationNote.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return await GetByAppointmentIdAsync(appt.Id, userId, roles);
    }

    public async Task<ServiceResult> DeleteNoteAsync(int noteId, string userId, IReadOnlyCollection<string> roles)
    {
        var note = await _context.ExaminationNotes
            .Include(en => en.Veterinarian)
            .FirstOrDefaultAsync(en => en.Id == noteId);

        if (note is null)
        {
            return ServiceResult.NotFound("Silinecek muayene notu bulunamadı.");
        }

        if (!ServiceHelpers.IsAdmin(roles) && note.Veterinarian?.UserId != userId)
        {
            return ServiceResult.Forbidden("Bu muayene notunu silme yetkiniz yok.");
        }

        _context.ExaminationNotes.Remove(note);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Muayene notu silindi.");
    }
}
