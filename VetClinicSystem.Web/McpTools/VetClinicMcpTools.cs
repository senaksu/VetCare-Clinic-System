using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Services.Interfaces;

namespace VetClinicSystem.Web.McpTools;

/// <summary>
/// Yapay zeka asistanlarının (Claude Desktop, VS Code, MCP Inspector vb.)
/// kimliği doğrulanmış kullanıcı adına çağırabileceği MCP araçlarını sunar.
/// Tüm iş kuralları MVC ve REST API ile ortak Servis Katmanı üzerinden yürütülür.
/// </summary>
[McpServerToolType]
public class VetClinicMcpTools
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAppointmentService _appointmentService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;
    private readonly IClinicCatalogService _catalogService;

    public VetClinicMcpTools(
        IHttpContextAccessor httpContextAccessor,
        IAppointmentService appointmentService,
        IVaccinationService vaccinationService,
        IPetService petService,
        IClinicCatalogService catalogService)
    {
        _httpContextAccessor = httpContextAccessor;
        _appointmentService = appointmentService;
        _vaccinationService = vaccinationService;
        _petService = petService;
        _catalogService = catalogService;
    }

    /// <summary>
    /// Belirli bir hizmet ve tarih için o gün boş olan veteriner hekimleri ve müsait saat dilimlerini listeler.
    /// </summary>
    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirtilen hizmet ID ve tarih (yyyy-AA-gg) için uygun veteriner hekimleri ve boş randevu saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Klinik hizmeti kimliği (ör. 1: Genel Muayene, 2: Aşı Uygulaması)")] int hizmetId,
        [Description("Randevu tarihi (yyyy-MM-dd formatında, ör. 2026-12-21)")] string tarih,
        [Description("İsteğe bağlı olarak yalnızca belirli bir veteriner hekim kimliği")] int? veterinerId = null)
    {
        EnsureAuthenticated();

        if (!DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return JsonSerializer.Serialize(new { success = false, message = "Geçersiz tarih formatı. Lütfen yyyy-MM-dd kullanın." }, JsonOptions);
        }

        var result = await _appointmentService.GetAvailableSlotsAsync(hizmetId, parsedDate, veterinerId);
        if (!result.Succeeded)
        {
            return JsonSerializer.Serialize(new { success = false, message = result.Message }, JsonOptions);
        }

        return JsonSerializer.Serialize(new { success = true, data = result.Data }, JsonOptions);
    }

    /// <summary>
    /// Kimliği doğrulanmış kullanıcının erişebildiği evcil hayvanın geçmiş ve yaklaşan/gecikmiş aşılarını döner.
    /// </summary>
    [McpServerTool(Name = "asi_takvimi")]
    [Description("Verilen evcil hayvan adına göre kullanıcının kendi hayvanının geçmiş ve yaklaşan/gecikmiş aşı kayıtlarını döndürür.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi)
    {
        var (userId, roles) = EnsureAuthenticated();
        var result = await _vaccinationService.GetByPetNameAsync(hayvanAdi, userId, roles);

        if (!result.Succeeded)
        {
            return JsonSerializer.Serialize(new { success = false, message = result.Message }, JsonOptions);
        }

        return JsonSerializer.Serialize(new { success = true, petName = hayvanAdi, vaccinations = result.Data }, JsonOptions);
    }

    /// <summary>
    /// Kimliği doğrulanmış kullanıcı adına 'Bekliyor' durumunda yeni randevu oluşturur; çakışma varsa nedenini ve alternatif saatleri açıklar.
    /// </summary>
    [McpServerTool(Name = "randevu_olustur")]
    [Description("Seçilen evcil hayvan, hizmet, veteriner, tarih (yyyy-MM-dd) ve saat (HH:mm) için 'Bekliyor' durumunda randevu oluşturur.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvan kimliği")] int evcilHayvanId,
        [Description("Klinik hizmeti kimliği")] int hizmetId,
        [Description("Veteriner hekim kimliği")] int veterinerId,
        [Description("Randevu tarihi (yyyy-MM-dd)")] string tarih,
        [Description("Randevu başlangıç saati (HH:mm, ör. 10:30)")] string saat,
        [Description("İsteğe bağlı randevu notu")] string? notlar = null)
    {
        var (userId, roles) = EnsureAuthenticated();

        if (!DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return JsonSerializer.Serialize(new { success = false, message = "Geçersiz tarih formatı. Lütfen yyyy-MM-dd kullanın." }, JsonOptions);
        }

        if (!TimeSpan.TryParseExact(saat, ["hh\\:mm", "h\\:mm"], CultureInfo.InvariantCulture, out var parsedTime))
        {
            return JsonSerializer.Serialize(new { success = false, message = "Geçersiz saat formatı. Lütfen HH:mm kullanın (ör. 10:30)." }, JsonOptions);
        }

        var result = await _appointmentService.CreateAsync(new AppointmentCreateDto
        {
            PetId = evcilHayvanId,
            ClinicServiceId = hizmetId,
            VeterinarianId = veterinerId,
            AppointmentDate = parsedDate,
            StartTime = parsedTime,
            Notes = notlar
        }, userId, roles);

        if (!result.Succeeded)
        {
            return JsonSerializer.Serialize(new { success = false, errorType = result.ErrorType.ToString(), message = result.Message }, JsonOptions);
        }

        return JsonSerializer.Serialize(new { success = true, message = result.Message, appointment = result.Data?.Appointment }, JsonOptions);
    }

    /// <summary>
    /// Kimliği doğrulanmış kullanıcının sahip olduğu (veya yetkili olduğu) evcil hayvanları listeler.
    /// </summary>
    [McpServerTool(Name = "evcil_hayvanlarim")]
    [Description("Kimliği doğrulanmış kullanıcının yetkili olduğu evcil hayvanları ID bilgileriyle listeler.")]
    public async Task<string> EvcilHayvanlarim()
    {
        var (userId, roles) = EnsureAuthenticated();
        var pets = await _petService.GetForUserAsync(userId, roles);
        return JsonSerializer.Serialize(new { success = true, pets }, JsonOptions);
    }

    /// <summary>
    /// Aktif klinik hizmetlerini süre ve ücret bilgileriyle listeler.
    /// </summary>
    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Kliniklerde sunulan aktif hizmetleri ID, süre ve ücret bilgileriyle listeler.")]
    public async Task<string> HizmetleriListele(
        [Description("İsteğe bağlı klinik kimliği")] int? klinikId = null)
    {
        EnsureAuthenticated();
        var services = await _catalogService.GetAllAsync(klinikId, activeOnly: true);
        return JsonSerializer.Serialize(new { success = true, services }, JsonOptions);
    }

    private (string UserId, IReadOnlyCollection<string> Roles) EnsureAuthenticated()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (user?.Identity?.IsAuthenticated != true || string.IsNullOrEmpty(userId))
        {
            throw new UnauthorizedAccessException("MCP araçlarını çağırmak için geçerli bir kimlik doğrulaması gereklidir.");
        }

        var roles = user.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToList();

        return (userId, roles);
    }
}
