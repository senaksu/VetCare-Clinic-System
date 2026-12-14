namespace VetClinicSystem.Web.Models.Enums;

/// <summary>
/// Sistemdeki ASP.NET Core Identity rol sabitlerini merkezi olarak tanımlar.
/// </summary>
public static class UserRoles
{
    /// <summary>Klinik, hizmet, hekim, randevu ve raporları tam yetkiyle yöneten yönetici rolü.</summary>
    public const string Admin = "Admin";

    /// <summary>Yalnızca kendi randevularını onaylayabilen, reddedebilen ve muayene/aşı kaydı girebilen hekim rolü.</summary>
    public const string Veteriner = "Veteriner";

    /// <summary>Kendi evcil hayvanlarını ve randevularını yönetebilen hayvan sahibi rolü.</summary>
    public const string Uye = "Uye";
}
