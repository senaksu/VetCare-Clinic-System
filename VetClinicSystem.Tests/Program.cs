using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetClinicSystem.Web.Data;
using VetClinicSystem.Web.Models.DTOs;
using VetClinicSystem.Web.Models.Entities;
using VetClinicSystem.Web.Models.Enums;
using VetClinicSystem.Web.Services.Implementations;
using VetClinicSystem.Web.Services.Interfaces;

var tempDb = Path.Combine(Path.GetTempPath(), $"vetclinic-phase2-test-{Guid.NewGuid():N}.db");

try
{
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddDbContext<ApplicationDbContext>(opt => opt.UseSqlite($"Data Source={tempDb}"));
    services.AddIdentityCore<ApplicationUser>(opt =>
    {
        opt.Password.RequiredLength = 3;
        opt.Password.RequireDigit = false;
        opt.Password.RequireUppercase = false;
        opt.Password.RequireLowercase = true;
        opt.Password.RequireNonAlphanumeric = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

    services.AddScoped<IClinicManagementService, ClinicManagementService>();
    services.AddScoped<IClinicCatalogService, ClinicCatalogService>();
    services.AddScoped<IVeterinarianManagementService, VeterinarianManagementService>();
    services.AddScoped<IPetService, PetService>();
    services.AddScoped<IVaccinationService, VaccinationService>();
    services.AddScoped<IAppointmentService, AppointmentService>();
    services.AddScoped<IExaminationService, ExaminationService>();
    services.AddScoped<IReportingService, ReportingService>();
    services.AddScoped<IUserManagementService, UserManagementService>();

    await using var provider = services.BuildServiceProvider();
    await DbInitializer.SeedAsync(provider);

    using var scope = provider.CreateScope();
    var sp = scope.ServiceProvider;
    var db = sp.GetRequiredService<ApplicationDbContext>();
    var userMgr = sp.GetRequiredService<UserManager<ApplicationUser>>();
    var petSvc = sp.GetRequiredService<IPetService>();
    var vacSvc = sp.GetRequiredService<IVaccinationService>();
    var apptSvc = sp.GetRequiredService<IAppointmentService>();
    var examSvc = sp.GetRequiredService<IExaminationService>();
    var catalogSvc = sp.GetRequiredService<IClinicCatalogService>();
    var reportSvc = sp.GetRequiredService<IReportingService>();
    var userMgmtSvc = sp.GetRequiredService<IUserManagementService>();
    var vetSvc = sp.GetRequiredService<IVeterinarianManagementService>();

    var admin = (await userMgr.FindByEmailAsync("b211210008@sakarya.edu.tr"))!;
    var ahmet = (await userMgr.FindByEmailAsync("ahmet@example.com"))!;
    var elif = (await userMgr.FindByEmailAsync("elif@example.com"))!;
    var drAyseUser = (await userMgr.FindByEmailAsync("dr.ayse@vetclinic.local"))!;
    var drMehmetUser = (await userMgr.FindByEmailAsync("dr.mehmet@vetclinic.local"))!;

    string[] adminRoles = [UserRoles.Admin];
    string[] uyeRoles = [UserRoles.Uye];
    string[] vetRoles = [UserRoles.Veteriner];

    var pamuk = await db.Pets.FirstAsync(p => p.Name == "Pamuk");
    var limon = await db.Pets.FirstAsync(p => p.Name == "Limon");
    var drAyse = await db.Veterinarians.FirstAsync(v => v.UserId == drAyseUser.Id);
    var drMehmet = await db.Veterinarians.FirstAsync(v => v.UserId == drMehmetUser.Id);
    var svcDis = await db.ClinicServices.FirstAsync(s => s.Name == "Diş Temizliği"); // 60 dk, 2200 TL
    var svcMuayene = await db.ClinicServices.FirstAsync(s => s.Name == "Genel Muayene"); // 30 dk, 750 TL

    static void Assert(bool cond, string name)
    {
        if (!cond) throw new Exception($"FAIL: {name}");
        Console.WriteLine($"PASS: {name}");
    }

    // 1. Seed Data & Admin check
    Assert(await userMgr.CheckPasswordAsync(admin, "sau"), "1. Seed Admin (b211210008@sakarya.edu.tr / sau) doğrulaması");

    // 2. IDOR: Elif, Ahmet'in evcil hayvanına (Pamuk) erişememeli
    var idorPet = await petSvc.GetByIdForUserAsync(pamuk.Id, elif.Id, uyeRoles);
    Assert(!idorPet.Succeeded && idorPet.ErrorType == ServiceErrorType.Forbidden, "2. IDOR: Üye başka üyenin hayvanını göremez");

    // 3. IDOR: Elif, Ahmet'in hayvanının aşı takvimini göremez
    var idorVac = await vacSvc.GetByPetIdAsync(pamuk.Id, elif.Id, uyeRoles);
    Assert(!idorVac.Succeeded && idorVac.ErrorType == ServiceErrorType.Forbidden, "3. IDOR: Üye başka üyenin aşısını göremez");

    // 4. Randevu oluşturma (snapshot + Bekliyor durumu)
    var nextWednesday = DateTime.Today.AddDays(1);
    while (nextWednesday.DayOfWeek != DayOfWeek.Wednesday) nextWednesday = nextWednesday.AddDays(1);

    var createOk = await apptSvc.CreateAsync(new AppointmentCreateDto
    {
        PetId = pamuk.Id,
        ClinicServiceId = svcDis.Id, // 60 dk, 2200 TL (Dr. Mehmet)
        VeterinarianId = drMehmet.Id,
        AppointmentDate = nextWednesday,
        StartTime = new TimeSpan(10, 0, 0),
        Notes = "Kontrol"
    }, ahmet.Id, uyeRoles);
    Assert(createOk.Succeeded && createOk.Data!.Appointment!.Status == AppointmentStatus.Bekliyor
        && createOk.Data.Appointment.DurationMinutes == 60
        && createOk.Data.Appointment.Price == 2200m,
        "4. Randevu Bekliyor durumunda ve snapshot süre/ücret ile oluştu");

    // 5. Çakışma motoru: 10:00-11:00 dolu iken 10:30'a randevu engellenmeli ve alternatif önerilmeli
    var conflict = await apptSvc.CreateAsync(new AppointmentCreateDto
    {
        PetId = pamuk.Id,
        ClinicServiceId = svcMuayene.Id,
        VeterinarianId = drMehmet.Id,
        AppointmentDate = nextWednesday,
        StartTime = new TimeSpan(10, 30, 0)
    }, ahmet.Id, uyeRoles);
    Assert(!conflict.Succeeded && conflict.ErrorType == ServiceErrorType.Conflict && conflict.Message.Contains("alternatif saatler"),
        "5. Çakışma motoru kesişen randevuyu reddetti ve alternatif saat önerdi");

    // 6. Bitişik slot (11:00-11:30) çakışma sayılmamalı
    var adjacent = await apptSvc.CreateAsync(new AppointmentCreateDto
    {
        PetId = pamuk.Id,
        ClinicServiceId = svcMuayene.Id,
        VeterinarianId = drMehmet.Id,
        AppointmentDate = nextWednesday,
        StartTime = new TimeSpan(11, 0, 0)
    }, ahmet.Id, uyeRoles);
    Assert(adjacent.Succeeded, "6. Bitiş anında başlayan bitişik randevu (11:00) kabul edildi");

    // 7. Hekimin yetkisi olmayan hizmet seçilememeli (Dr. Ayşe Diş Temizliği yapmıyor)
    var wrongService = await apptSvc.CreateAsync(new AppointmentCreateDto
    {
        PetId = pamuk.Id,
        ClinicServiceId = svcDis.Id,
        VeterinarianId = drAyse.Id,
        AppointmentDate = nextWednesday,
        StartTime = new TimeSpan(13, 0, 0)
    }, ahmet.Id, uyeRoles);
    Assert(!wrongService.Succeeded && wrongService.ErrorType == ServiceErrorType.Validation,
        "7. Hekimin sunmadığı hizmet için randevu engellendi");

    // 8. Başka veteriner başkasının randevusunu onaylayamaz (IDOR)
    var vetIdor = await apptSvc.UpdateStatusAsync(createOk.Data!.Appointment!.Id, AppointmentStatus.Onaylandi, drAyseUser.Id, vetRoles);
    Assert(!vetIdor.Succeeded && vetIdor.ErrorType == ServiceErrorType.Forbidden,
        "8. IDOR: Veteriner başka hekimin randevusunu onaylayamaz");

    // 9. Bekliyor durumundaki randevuya muayene notu girilemez; onaylanınca ilgili hekim girebilir
    var approve = await apptSvc.UpdateStatusAsync(createOk.Data.Appointment.Id, AppointmentStatus.Onaylandi, drMehmetUser.Id, vetRoles);
    Assert(approve.Succeeded, "9a. İlgili veteriner kendi randevusunu onayladı");

    var examByOtherVet = await examSvc.SaveNoteAsync(new ExaminationNoteSaveDto
    {
        AppointmentId = createOk.Data.Appointment.Id,
        Diagnosis = "Test",
        TreatmentNotes = "Test"
    }, drAyseUser.Id, vetRoles);
    Assert(!examByOtherVet.Succeeded && examByOtherVet.ErrorType == ServiceErrorType.Forbidden,
        "9b. Başka veteriner muayene notu giremez");

    var examOk = await examSvc.SaveNoteAsync(new ExaminationNoteSaveDto
    {
        AppointmentId = createOk.Data.Appointment.Id,
        Diagnosis = "Diş taşı temizliği yapıldı",
        TreatmentNotes = "Sorunsuz tamamlandı"
    }, drMehmetUser.Id, vetRoles);
    Assert(examOk.Succeeded, "9c. İlgili veteriner onaylı randevuya muayene notu girdi");

    // 10. Hizmet ücreti güncellenince mevcut randevu snapshot ücreti değişmemeli + Raporlama
    await catalogSvc.UpdateAsync(new ClinicServiceSaveDto
    {
        Id = svcDis.Id,
        ClinicId = svcDis.ClinicId,
        Name = svcDis.Name,
        Description = svcDis.Description,
        DurationMinutes = 60,
        Price = 3000m,
        IsActive = true
    });
    var fetched = await apptSvc.GetByIdForUserAsync(createOk.Data.Appointment.Id, ahmet.Id, uyeRoles);
    Assert(fetched.Data!.Price == 2200m, "10. Hizmet fiyatı artırılsa da randevu snapshot ücreti (2200 TL) korundu");

    var report = await reportSvc.GetClinicReportAsync();
    Assert(report.TotalRevenue > 0 && report.ByService.Count > 0 && report.ByMonth.Count >= 4,
        "11. LINQ raporlama çok aylı ciro ve hizmet dağılımını hesapladı");

    // 12. Dr. Ayşe Hasta Listesi <-> Aşı Kayıtları kapsam uyumu (Karabaş hem Hasta Listesi hem Aşı'da erişilebilir)
    var drAysePets = await petSvc.GetForUserAsync(drAyseUser.Id, vetRoles);
    Assert(drAysePets.Any(p => p.Name == "Pamuk") && drAysePets.Any(p => p.Name == "Karabaş") && !drAysePets.Any(p => p.Name == "Limon"),
        "12. Veteriner Hasta Listesi kendi baktığı/aşıladığı hastaları (Pamuk & Karabaş) kapsıyor, başkasının hastasını (Limon) içermiyor");

    // 13. Gelecek tarihli onaylı randevu 'Tamamlandı' yapılamaz
    var futureComplete = await apptSvc.UpdateStatusAsync(createOk.Data.Appointment.Id, AppointmentStatus.Tamamlandi, drMehmetUser.Id, vetRoles);
    Assert(!futureComplete.Succeeded && futureComplete.ErrorType == ServiceErrorType.Validation,
        "13. Gelecek tarihli randevunun Tamamlandı işaretlenmesi engellendi");

    // 14. Dinamik aşı gün farkı metni (DueRelativeText) ve Güncel/Yapıldı rozeti doğrulaması
    var ahmetVacs = await vacSvc.GetAllForUserAsync(ahmet.Id, uyeRoles);
    Assert(ahmetVacs.Any(v => v.DueStatus == VaccinationDueStatus.Gecikti && v.DueRelativeText.Contains("gün gecikti"))
        && ahmetVacs.Any(v => v.DueStatus == VaccinationDueStatus.Yaklasiyor && v.DueRelativeText.Contains("gün kaldı"))
        && ahmetVacs.Any(v => v.DueStatus == VaccinationDueStatus.Yapildi && v.DueStatusLabel == "Güncel"),
        "14. Dinamik aşı gecikme/kalan gün metni ve Güncel rozeti doğrulandı");

    // 15. Admin kendi rolünü değiştiremez ve hekim profili olmayan Üye doğrudan Veteriner yapılamaz
    var selfDemote = await userMgmtSvc.UpdateUserRoleAsync(admin.Id, UserRoles.Uye, admin.Id);
    Assert(!selfDemote.Succeeded, "15a. Admin kendi rolünü düşüremez");

    var nakedVetPromote = await userMgmtSvc.UpdateUserRoleAsync(ahmet.Id, UserRoles.Veteriner, admin.Id);
    Assert(!nakedVetPromote.Succeeded && nakedVetPromote.ErrorType == ServiceErrorType.Validation,
        "15b. Hekim profili olmayan üyenin doğrudan Veteriner rolüne alınması engellendi");

    // 16. Öğle arası (12:30-13:30) doğrudan engeli ve 60 dk hizmet süresi taşması (11:45 -> 12:45)
    var wedDisSlots = await apptSvc.GetAvailableSlotsAsync(svcDis.Id, nextWednesday, drMehmet.Id);
    var wedAllDis = wedDisSlots.Data!.Single().AllSlots;
    var lunchSlot = wedAllDis.Single(s => s.StartTime == new TimeSpan(12, 30, 0));
    var overflowLunchSlot = wedAllDis.Single(s => s.StartTime == new TimeSpan(11, 45, 0));
    Assert(!lunchSlot.IsAvailable && lunchSlot.StatusCode == "LunchBreak" && lunchSlot.StatusLabel == "Öğle Arası",
        "16a. Öğle arası saati (12:30) AllSlots içinde 'LunchBreak / Öğle Arası' olarak işaretlendi");
    Assert(!overflowLunchSlot.IsAvailable && overflowLunchSlot.StatusCode == "InsufficientDuration"
        && overflowLunchSlot.UnavailableReason!.Contains("öğle arasına taşıyor"),
        "16b. 60 dk hizmetin öğle arasına taşan saati (11:45) 'InsufficientDuration' nedeni ile engellendi");

    var bookIntoLunch = await apptSvc.CreateAsync(new AppointmentCreateDto
    {
        PetId = pamuk.Id,
        ClinicServiceId = svcDis.Id,
        VeterinarianId = drMehmet.Id,
        AppointmentDate = nextWednesday,
        StartTime = new TimeSpan(11, 45, 0)
    }, ahmet.Id, uyeRoles);
    Assert(!bookIntoLunch.Succeeded && bookIntoLunch.ErrorType == ServiceErrorType.Conflict && bookIntoLunch.Message.Contains("öğle arası"),
        "16c. Öğle arasına taşan saate randevu oluşturma (API/MCP/MVC ortak servisi) reddedildi");

    // 17. Tarih bazlı tekil saatlik izin (VeterinarianBlockedSlot) çakışma koruması ve yalnızca ilgili günde geçerli olma kuralı
    var conflictBlock = await vetSvc.AddBlockedSlotAsync(new VeterinarianBlockedSlotCreateDto
    {
        VeterinarianId = drMehmet.Id,
        BlockedDate = nextWednesday,
        StartTime = new TimeSpan(10, 30, 0),
        EndTime = new TimeSpan(11, 30, 0),
        Reason = "Çakışan toplantı"
    }, drMehmetUser.Id, isAdmin: false);
    Assert(!conflictBlock.Succeeded && conflictBlock.ErrorType == ServiceErrorType.Conflict && conflictBlock.Message.Contains("Pamuk"),
        "17a. Mevcut onaylı/bekleyen randevuyla çakışan saatlik izin bloğu engellendi ve randevuyu bildirdi");

    var okBlock = await vetSvc.AddBlockedSlotAsync(new VeterinarianBlockedSlotCreateDto
    {
        VeterinarianId = drMehmet.Id,
        BlockedDate = nextWednesday,
        StartTime = new TimeSpan(15, 0, 0),
        EndTime = new TimeSpan(16, 30, 0),
        Reason = "Cerrahi konsültasyon"
    }, drMehmetUser.Id, isAdmin: false);
    Assert(okBlock.Succeeded, "17b. Çakışmasız tarih bazlı tekil saat bloğu (15:00-16:30) kaydedildi");

    // 18. Dolu / Öğle Arası / İzinli / Taşan / Müsait slotların API & UI AllSlots cevabında eksiksiz doğrulanması
    var afterBlockSlots = (await apptSvc.GetAvailableSlotsAsync(svcDis.Id, nextWednesday, drMehmet.Id)).Data!.Single();
    var booked10 = afterBlockSlots.AllSlots.Single(s => s.StartTime == new TimeSpan(10, 0, 0));
    var overflowBlock1415 = afterBlockSlots.AllSlots.Single(s => s.StartTime == new TimeSpan(14, 15, 0));
    var blocked15 = afterBlockSlots.AllSlots.Single(s => s.StartTime == new TimeSpan(15, 0, 0));
    var free1630 = afterBlockSlots.AllSlots.Single(s => s.StartTime == new TimeSpan(16, 30, 0));

    Assert(!booked10.IsAvailable && booked10.StatusCode == "Booked" && booked10.UnavailableReason!.Contains("Bu saat dolu"),
        "18a. Dolu slota tıklama API cevabı ('Booked' + açıklama) doğrulandı");
    Assert(!overflowBlock1415.IsAvailable && overflowBlock1415.StatusCode == "InsufficientDuration",
        "18b. Hekimin 15:00 izin bloğuna taşan 14:15 (60 dk) slotu 'InsufficientDuration' olarak işaretlendi");
    Assert(!blocked15.IsAvailable && blocked15.StatusCode == "VetBlocked" && blocked15.UnavailableReason!.Contains("Cerrahi konsültasyon"),
        "18c. İzinli slot ('VetBlocked' + özel açıklama) doğrulandı");
    Assert(free1630.IsAvailable && free1630.StatusCode == "Available",
        "18d. Tekil blok bittikten sonraki 16:30 slotu aynı gün içinde çalışmaya açık kaldı");

    var followingWednesdaySlots = (await apptSvc.GetAvailableSlotsAsync(svcDis.Id, nextWednesday.AddDays(7), drMehmet.Id)).Data!.Single();
    Assert(followingWednesdaySlots.AllSlots.Single(s => s.StartTime == new TimeSpan(15, 0, 0)).IsAvailable,
        "18e. Tekil saat bloğu yalnızca seçilen tarihte geçerli oldu; sonraki hafta Çarşamba 15:00 açık kaldı");

    // 19. Haftalık müsaitlik daraltmada öğle arası sınırı ve mevcut gelecekteki randevuyu dışarıda bırakma koruması
    var currentAvails = (await vetSvc.GetAvailabilitiesAsync(drMehmet.Id)).Data!;
    var invalidBreakBounds = currentAvails.Select(a => new VeterinarianAvailabilityDto
    {
        VeterinarianId = a.VeterinarianId,
        DayOfWeek = a.DayOfWeek,
        StartTime = a.DayOfWeek == DayOfWeek.Wednesday ? new TimeSpan(14, 0, 0) : a.StartTime,
        EndTime = a.EndTime,
        BreakStartTime = a.BreakStartTime,
        BreakEndTime = a.BreakEndTime,
        IsAvailable = a.IsAvailable
    }).ToList();
    var breakBoundsFail = await vetSvc.SaveAvailabilitiesAsync(drMehmet.Id, invalidBreakBounds, drMehmetUser.Id, isAdmin: false);
    Assert(!breakBoundsFail.Succeeded && breakBoundsFail.ErrorType == ServiceErrorType.Validation,
        "19a. Çalışma aralığı dışına düşen öğle arası tanımı (12:30 < 14:00) doğrulamayla engellendi");

    var narrowedExcludingAppt = currentAvails.Select(a => new VeterinarianAvailabilityDto
    {
        VeterinarianId = a.VeterinarianId,
        DayOfWeek = a.DayOfWeek,
        StartTime = a.DayOfWeek == DayOfWeek.Wednesday ? new TimeSpan(11, 0, 0) : a.StartTime,
        EndTime = a.EndTime,
        BreakStartTime = a.BreakStartTime,
        BreakEndTime = a.BreakEndTime,
        IsAvailable = a.IsAvailable
    }).ToList();
    var narrowFail = await vetSvc.SaveAvailabilitiesAsync(drMehmet.Id, narrowedExcludingAppt, drMehmetUser.Id, isAdmin: false);
    Assert(!narrowFail.Succeeded && narrowFail.ErrorType == ServiceErrorType.Conflict && narrowFail.Message.Contains("Pamuk"),
        "19b. Mevcut randevuyu (10:00-11:00 Pamuk) dışarıda bırakan çalışma saati daraltması engellendi");

    Console.WriteLine("ALL PHASE 2, AUDIT & CALENDAR ENGINE TESTS PASSED!");
}
finally
{
    if (File.Exists(tempDb))
    {
        try { File.Delete(tempDb); } catch { }
    }
}
