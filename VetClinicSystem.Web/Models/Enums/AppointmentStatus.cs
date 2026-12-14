namespace VetClinicSystem.Web.Models.Enums;

/// <summary>
/// Randevunun yaşam döngüsü boyunca alabileceği durumları temsil eder.
/// </summary>
public enum AppointmentStatus
{
    /// <summary>Üye tarafından oluşturuldu, Admin veya ilgili Veteriner onayı bekliyor.</summary>
    Bekliyor = 0,

    /// <summary>Admin veya ilgili Veteriner tarafından onaylandı.</summary>
    Onaylandi = 1,

    /// <summary>Admin veya ilgili Veteriner tarafından reddedildi (çakışma slotunu serbest bırakır).</summary>
    Reddedildi = 2,

    /// <summary>Muayene/hizmet tamamlandı.</summary>
    Tamamlandi = 3,

    /// <summary>Randevu iptal edildi (çakışma slotunu serbest bırakır).</summary>
    IptalEdildi = 4
}
