using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Enums;

namespace VetClinicSystem.Web.Services.Interfaces;

/// <summary>
/// Randevu müsaitlik motoru, çakışma doğrulaması, durum geçişleri ve IDOR korumalı randevu işlemlerini yönetir.
/// </summary>
public interface IAppointmentService
{
    /// <summary>
    /// Belirli bir hizmet ve tarih için (isteğe bağlı olarak tek bir hekim için) gerçekten müsait olan
    /// veteriner hekimleri ve çakışmasız saat dilimlerini hesaplar.
    /// </summary>
    Task<ServiceResult<List<AvailableVeterinarianSlotsDto>>> GetAvailableSlotsAsync(
        int clinicServiceId,
        DateTime date,
        int? veterinarianId = null);

    Task<List<AppointmentDto>> GetForUserAsync(
        string userId,
        IReadOnlyCollection<string> roles,
        AppointmentFilterDto? filter = null);

    Task<ServiceResult<AppointmentDto>> GetByIdForUserAsync(
        int appointmentId,
        string userId,
        IReadOnlyCollection<string> roles);

    /// <summary>
    /// Çakışma, klinik/hekim çalışma saati ve hizmet yetkisi kurallarını kontrol ederek
    /// "Bekliyor" durumunda yeni randevu oluşturur; çakışma varsa alternatif saat önerir.
    /// </summary>
    Task<ServiceResult<AppointmentCreateResultDto>> CreateAsync(
        AppointmentCreateDto dto,
        string userId,
        IReadOnlyCollection<string> roles,
        string? ownerUserIdOverride = null);

    Task<ServiceResult<AppointmentDto>> UpdateStatusAsync(
        int appointmentId,
        AppointmentStatus newStatus,
        string userId,
        IReadOnlyCollection<string> roles);

    Task<ServiceResult> DeleteAsync(
        int appointmentId,
        string userId,
        IReadOnlyCollection<string> roles);
}
