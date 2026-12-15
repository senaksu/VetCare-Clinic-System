using VetClinicSystem.Web.Models.DTOs;

namespace VetClinicSystem.Web.Services.Interfaces;

/// <summary>
/// Randevu muayene notlarının rol ve hekim bazlı güvenlik sınırları içinde yönetimini sağlar.
/// </summary>
public interface IExaminationService
{
    Task<List<ExaminationNoteDto>> GetForUserAsync(string userId, IReadOnlyCollection<string> roles, int? petId = null);
    Task<ServiceResult<ExaminationNoteDto>> GetByAppointmentIdAsync(int appointmentId, string userId, IReadOnlyCollection<string> roles);
    Task<ServiceResult<ExaminationNoteDto>> SaveNoteAsync(ExaminationNoteSaveDto dto, string userId, IReadOnlyCollection<string> roles);
    Task<ServiceResult> DeleteNoteAsync(int noteId, string userId, IReadOnlyCollection<string> roles);
}
