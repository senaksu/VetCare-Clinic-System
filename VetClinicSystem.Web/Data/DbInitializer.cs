using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Web.Models.Entities;
using VetClinicSystem.Web.Models.Enums;

namespace VetClinicSystem.Web.Data;

/// <summary>
/// Uygulama ilk çalıştırıldığında roller, zorunlu Admin hesabı ve örnek test verilerini
/// idempotent (tekrar çalıştırılabilir) şekilde veritabanına ekler.
/// </summary>
public static class DbInitializer
{
    /// <summary>
    /// Veritabanı migrasyonlarını uygular ve başlangıç verilerini oluşturur.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // Bekleyen migration varsa uygula; yoksa tabloların varlığını garanti et
        if ((await context.Database.GetPendingMigrationsAsync()).Any())
        {
            await context.Database.MigrateAsync();
        }
        else
        {
            await context.Database.EnsureCreatedAsync();
        }

        // 1. Rolleri oluştur
        string[] roles = [UserRoles.Admin, UserRoles.Veteriner, UserRoles.Uye];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Zorunlu Admin kullanıcısını oluştur: b211210008@sakarya.edu.tr / sau
        await EnsureUserWithRoleAsync(
            userManager,
            email: "b211210008@sakarya.edu.tr",
            fullName: "Sistem Yöneticisi",
            password: "sau",
            role: UserRoles.Admin);

        // Domain verileri zaten mevcutsa tekrar ekleme
        if (await context.Clinics.AnyAsync())
        {
            return;
        }

        // 3. Örnek Klinikler (çoklu klinik desteği)
        var clinicMerkez = new Clinic
        {
            Name = "Sakarya Merkez Veteriner Kliniği",
            Address = "Atatürk Bulvarı, Adapazarı / Sakarya",
            Phone = "0264 211 00 10",
            OpeningTime = new TimeSpan(9, 0, 0),
            ClosingTime = new TimeSpan(19, 0, 0),
            IsActive = true
        };

        var clinicSerdivan = new Clinic
        {
            Name = "Serdivan Pati Veteriner Kliniği",
            Address = "Bağlar Caddesi, Serdivan / Sakarya",
            Phone = "0264 211 00 20",
            OpeningTime = new TimeSpan(9, 30, 0),
            ClosingTime = new TimeSpan(18, 30, 0),
            IsActive = true
        };

        context.Clinics.AddRange(clinicMerkez, clinicSerdivan);
        await context.SaveChangesAsync();

        // 4. Klinik Hizmetleri
        var svcMuayene = new ClinicService
        {
            ClinicId = clinicMerkez.Id,
            Name = "Genel Muayene",
            Description = "Fiziksel muayene, ateş/nabız kontrolü ve genel sağlık değerlendirmesi.",
            DurationMinutes = 30,
            Price = 750.00m,
            IsActive = true
        };
        var svcAsi = new ClinicService
        {
            ClinicId = clinicMerkez.Id,
            Name = "Aşı Uygulaması",
            Description = "Kedi/köpek rutin aşı uygulaması ve aşı karnesi takibi.",
            DurationMinutes = 20,
            Price = 600.00m,
            IsActive = true
        };
        var svcDis = new ClinicService
        {
            ClinicId = clinicMerkez.Id,
            Name = "Diş Temizliği",
            Description = "Ultrasonik diş taşı temizliği ve ağız sağlığı kontrolü.",
            DurationMinutes = 60,
            Price = 2200.00m,
            IsActive = true
        };
        var svcKisirlastirma = new ClinicService
        {
            ClinicId = clinicMerkez.Id,
            Name = "Kısırlaştırma Operasyonu",
            Description = "Pre-op kan kontrolü ve operasyon sonrası bakım dahil cerrahi işlem.",
            DurationMinutes = 90,
            Price = 4500.00m,
            IsActive = true
        };
        var svcBakim = new ClinicService
        {
            ClinicId = clinicSerdivan.Id,
            Name = "Tıraş ve Bakım",
            Description = "Hijyenik tırnak kesimi, kulak temizliği ve tüy bakımı.",
            DurationMinutes = 45,
            Price = 900.00m,
            IsActive = true
        };
        var svcSerdivanMuayene = new ClinicService
        {
            ClinicId = clinicSerdivan.Id,
            Name = "Egzotik ve Küçük Hayvan Muayenesi",
            Description = "Kuş, tavşan ve küçük memeliler için uzman muayenesi.",
            DurationMinutes = 30,
            Price = 850.00m,
            IsActive = true
        };

        context.ClinicServices.AddRange(
            svcMuayene, svcAsi, svcDis, svcKisirlastirma, svcBakim, svcSerdivanMuayene);
        await context.SaveChangesAsync();

        // 5. Veteriner Hekim Kullanıcı Hesapları ve Profilleri
        var vetUser1 = await EnsureUserWithRoleAsync(
            userManager, "dr.ayse@vetclinic.local", "Vet. Hek. Ayşe Demir", "Vet123!", UserRoles.Veteriner);
        var vetUser2 = await EnsureUserWithRoleAsync(
            userManager, "dr.mehmet@vetclinic.local", "Vet. Hek. Mehmet Kaya", "Vet123!", UserRoles.Veteriner);
        var vetUser3 = await EnsureUserWithRoleAsync(
            userManager, "dr.zeynep@vetclinic.local", "Vet. Hek. Zeynep Aksoy", "Vet123!", UserRoles.Veteriner);

        var vet1 = new Veterinarian
        {
            UserId = vetUser1.Id,
            ClinicId = clinicMerkez.Id,
            FullName = vetUser1.FullName,
            Specialty = "Küçük Hayvan ve İç Hastalıkları",
            Bio = "10 yılı aşkın küçük hayvan muayenesi, koruyucu hekimlik ve aşı takibi deneyimi.",
            IsActive = true
        };
        var vet2 = new Veterinarian
        {
            UserId = vetUser2.Id,
            ClinicId = clinicMerkez.Id,
            FullName = vetUser2.FullName,
            Specialty = "Cerrahi ve Diş Hekimliği",
            Bio = "Yumuşak doku cerrahisi, kısırlaştırma ve veteriner diş hekimliği uzmanı.",
            IsActive = true
        };
        var vet3 = new Veterinarian
        {
            UserId = vetUser3.Id,
            ClinicId = clinicSerdivan.Id,
            FullName = vetUser3.FullName,
            Specialty = "Egzotik Hayvan ve Dermatoloji",
            Bio = "Egzotik türler, deri hastalıkları ve bakım protokolleri konusunda uzman.",
            IsActive = true
        };

        context.Veterinarians.AddRange(vet1, vet2, vet3);
        await context.SaveChangesAsync();

        // 6. Hekim - Hizmet Yetkileri (M-N)
        context.VeterinarianServices.AddRange(
            new VeterinarianService { VeterinarianId = vet1.Id, ClinicServiceId = svcMuayene.Id },
            new VeterinarianService { VeterinarianId = vet1.Id, ClinicServiceId = svcAsi.Id },
            new VeterinarianService { VeterinarianId = vet2.Id, ClinicServiceId = svcMuayene.Id },
            new VeterinarianService { VeterinarianId = vet2.Id, ClinicServiceId = svcDis.Id },
            new VeterinarianService { VeterinarianId = vet2.Id, ClinicServiceId = svcKisirlastirma.Id },
            new VeterinarianService { VeterinarianId = vet3.Id, ClinicServiceId = svcBakim.Id },
            new VeterinarianService { VeterinarianId = vet3.Id, ClinicServiceId = svcSerdivanMuayene.Id }
        );

        // 7. Hekim Müsaitlik Saatleri (Pazartesi - Cumartesi)
        DayOfWeek[] workDays =
        [
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
        ];

        foreach (var day in workDays)
        {
            var hasWeekdayLunch = day != DayOfWeek.Saturday;
            TimeSpan? lunchStart = hasWeekdayLunch ? new TimeSpan(12, 30, 0) : null;
            TimeSpan? lunchEnd = hasWeekdayLunch ? new TimeSpan(13, 30, 0) : null;

            context.VeterinarianAvailabilities.AddRange(
                new VeterinarianAvailability
                {
                    VeterinarianId = vet1.Id,
                    DayOfWeek = day,
                    StartTime = new TimeSpan(9, 0, 0),
                    EndTime = new TimeSpan(17, 0, 0),
                    BreakStartTime = lunchStart,
                    BreakEndTime = lunchEnd,
                    IsAvailable = true
                },
                new VeterinarianAvailability
                {
                    VeterinarianId = vet2.Id,
                    DayOfWeek = day,
                    StartTime = new TimeSpan(10, 0, 0),
                    EndTime = new TimeSpan(18, 30, 0),
                    BreakStartTime = lunchStart,
                    BreakEndTime = lunchEnd,
                    IsAvailable = true
                },
                new VeterinarianAvailability
                {
                    VeterinarianId = vet3.Id,
                    DayOfWeek = day,
                    StartTime = new TimeSpan(9, 30, 0),
                    EndTime = new TimeSpan(17, 30, 0),
                    BreakStartTime = lunchStart,
                    BreakEndTime = lunchEnd,
                    IsAvailable = true
                });
        }

        // Örnek tarih bazlı tekil saat bloklama (istisna takvimi)
        var nextThursday = GetNextWeekday(DateTime.Today.AddDays(1), DayOfWeek.Thursday);
        context.VeterinarianBlockedSlots.Add(new VeterinarianBlockedSlot
        {
            VeterinarianId = vet1.Id,
            BlockedDate = nextThursday,
            StartTime = new TimeSpan(15, 0, 0),
            EndTime = new TimeSpan(16, 30, 0),
            Reason = "Klinik içi vaka değerlendirme toplantısı"
        });
        await context.SaveChangesAsync();

        // 8. Örnek Üyeler (Hayvan Sahipleri)
        var member1 = await EnsureUserWithRoleAsync(
            userManager, "ahmet@example.com", "Ahmet Yılmaz", "Uye123!", UserRoles.Uye);
        var member2 = await EnsureUserWithRoleAsync(
            userManager, "elif@example.com", "Elif Kaya", "Uye123!", UserRoles.Uye);

        // 9. Örnek Evcil Hayvanlar
        var petPamuk = new Pet
        {
            OwnerId = member1.Id,
            Name = "Pamuk",
            Species = "Kedi",
            Breed = "Van Kedisi",
            BirthDate = DateTime.Today.AddYears(-2).AddMonths(-3),
            WeightKg = 4.20m
        };
        var petKarabas = new Pet
        {
            OwnerId = member1.Id,
            Name = "Karabaş",
            Species = "Köpek",
            Breed = "Golden Retriever",
            BirthDate = DateTime.Today.AddYears(-4),
            WeightKg = 29.50m
        };
        var petLimon = new Pet
        {
            OwnerId = member2.Id,
            Name = "Limon",
            Species = "Kuş",
            Breed = "Muhabbet Kuşu",
            BirthDate = DateTime.Today.AddYears(-1).AddMonths(-6),
            WeightKg = 0.05m
        };

        context.Pets.AddRange(petPamuk, petKarabas, petLimon);
        await context.SaveChangesAsync();

        // 10. Örnek Aşı Kayıtları
        context.VaccinationRecords.AddRange(
            new VaccinationRecord
            {
                PetId = petPamuk.Id,
                VeterinarianId = vet1.Id,
                VaccineName = "Kedi Karma Aşısı (FVRCP)",
                AdministeredDate = DateTime.Today.AddMonths(-11),
                NextDueDate = DateTime.Today.AddDays(14),
                Notes = "Yıllık tekrar dozu yaklaşıyor."
            },
            new VaccinationRecord
            {
                PetId = petPamuk.Id,
                VeterinarianId = vet1.Id,
                VaccineName = "Kuduz Aşısı",
                AdministeredDate = DateTime.Today.AddMonths(-6),
                NextDueDate = DateTime.Today.AddMonths(6),
                Notes = "Sorunsuz uygulandı."
            },
            new VaccinationRecord
            {
                PetId = petKarabas.Id,
                VeterinarianId = vet1.Id,
                VaccineName = "Köpek Karma Aşısı (DHPPi-L)",
                AdministeredDate = DateTime.Today.AddYears(-1).AddDays(-10),
                NextDueDate = DateTime.Today.AddDays(-10),
                Notes = "Yıllık karma aşı rapel takibi."
            }
        );

        // 11. Örnek Randevular ve Muayene Notları (Çok aylı raporlama + onay kuyruğu için gerçekçi dağılım)
        var threeMonthsAgo = GetLastWeekday(DateTime.Today.AddMonths(-3), DayOfWeek.Wednesday);
        var twoMonthsAgo = GetLastWeekday(DateTime.Today.AddMonths(-2), DayOfWeek.Thursday);
        var oneMonthAgo = GetLastWeekday(DateTime.Today.AddMonths(-1), DayOfWeek.Friday);
        var pastMonday = GetLastWeekday(DateTime.Today.AddDays(-7), DayOfWeek.Monday);
        var nextMonday = GetNextWeekday(DateTime.Today.AddDays(1), DayOfWeek.Monday);
        var nextTuesday = GetNextWeekday(DateTime.Today.AddDays(1), DayOfWeek.Tuesday);

        var histAppt1 = new Appointment
        {
            ClinicId = clinicMerkez.Id,
            PetId = petKarabas.Id,
            VeterinarianId = vet1.Id,
            ClinicServiceId = svcMuayene.Id,
            AppointmentDate = threeMonthsAgo,
            StartTime = new TimeSpan(10, 30, 0),
            EndTime = new TimeSpan(11, 0, 0),
            DurationMinutesSnapshot = svcMuayene.DurationMinutes,
            PriceSnapshot = svcMuayene.Price,
            Status = AppointmentStatus.Tamamlandi,
            Notes = "Rutin eklem ve kilo kontrolü."
        };

        var histAppt2 = new Appointment
        {
            ClinicId = clinicMerkez.Id,
            PetId = petPamuk.Id,
            VeterinarianId = vet1.Id,
            ClinicServiceId = svcAsi.Id,
            AppointmentDate = twoMonthsAgo,
            StartTime = new TimeSpan(14, 0, 0),
            EndTime = new TimeSpan(14, 20, 0),
            DurationMinutesSnapshot = svcAsi.DurationMinutes,
            PriceSnapshot = svcAsi.Price,
            Status = AppointmentStatus.Tamamlandi,
            Notes = "İç-dış parazit ve rutin aşı kontrolü."
        };

        var histAppt3 = new Appointment
        {
            ClinicId = clinicSerdivan.Id,
            PetId = petLimon.Id,
            VeterinarianId = vet3.Id,
            ClinicServiceId = svcBakim.Id,
            AppointmentDate = oneMonthAgo,
            StartTime = new TimeSpan(11, 0, 0),
            EndTime = new TimeSpan(11, 45, 0),
            DurationMinutesSnapshot = svcBakim.DurationMinutes,
            PriceSnapshot = svcBakim.Price,
            Status = AppointmentStatus.Tamamlandi,
            Notes = "Gaga ve tırnak bakımı."
        };

        var completedAppt = new Appointment
        {
            ClinicId = clinicMerkez.Id,
            PetId = petPamuk.Id,
            VeterinarianId = vet1.Id,
            ClinicServiceId = svcMuayene.Id,
            AppointmentDate = pastMonday,
            StartTime = new TimeSpan(10, 0, 0),
            EndTime = new TimeSpan(10, 30, 0),
            DurationMinutesSnapshot = svcMuayene.DurationMinutes,
            PriceSnapshot = svcMuayene.Price,
            Status = AppointmentStatus.Tamamlandi,
            Notes = "Genel kontrol ve iştah durumu değerlendirmesi."
        };

        var approvedAppt = new Appointment
        {
            ClinicId = clinicMerkez.Id,
            PetId = petKarabas.Id,
            VeterinarianId = vet2.Id,
            ClinicServiceId = svcDis.Id,
            AppointmentDate = nextMonday,
            StartTime = new TimeSpan(11, 0, 0),
            EndTime = new TimeSpan(12, 0, 0),
            DurationMinutesSnapshot = svcDis.DurationMinutes,
            PriceSnapshot = svcDis.Price,
            Status = AppointmentStatus.Onaylandi,
            Notes = "Diş taşı kontrolü ve temizlik."
        };

        var pendingVet1Appt = new Appointment
        {
            ClinicId = clinicMerkez.Id,
            PetId = petPamuk.Id,
            VeterinarianId = vet1.Id,
            ClinicServiceId = svcAsi.Id,
            AppointmentDate = nextTuesday,
            StartTime = new TimeSpan(11, 0, 0),
            EndTime = new TimeSpan(11, 20, 0),
            DurationMinutesSnapshot = svcAsi.DurationMinutes,
            PriceSnapshot = svcAsi.Price,
            Status = AppointmentStatus.Bekliyor,
            Notes = "Karma aşı tekrar dozu."
        };

        var pendingAppt = new Appointment
        {
            ClinicId = clinicSerdivan.Id,
            PetId = petLimon.Id,
            VeterinarianId = vet3.Id,
            ClinicServiceId = svcSerdivanMuayene.Id,
            AppointmentDate = nextTuesday,
            StartTime = new TimeSpan(14, 0, 0),
            EndTime = new TimeSpan(14, 30, 0),
            DurationMinutesSnapshot = svcSerdivanMuayene.DurationMinutes,
            PriceSnapshot = svcSerdivanMuayene.Price,
            Status = AppointmentStatus.Bekliyor,
            Notes = "Mevsimsel tüy değişimi ve vitamin kontrolü."
        };

        context.Appointments.AddRange(histAppt1, histAppt2, histAppt3, completedAppt, approvedAppt, pendingVet1Appt, pendingAppt);
        await context.SaveChangesAsync();

        context.ExaminationNotes.AddRange(
            new ExaminationNote
            {
                AppointmentId = histAppt1.Id,
                VeterinarianId = vet1.Id,
                Diagnosis = "Eklem hareket açıklığı ve genel kondisyon normal",
                TreatmentNotes = "Ağırlık takibi yapıldı (29,5 kg). Eklem destekleyici beslenme planı sürdürülecek."
            },
            new ExaminationNote
            {
                AppointmentId = completedAppt.Id,
                VeterinarianId = vet1.Id,
                Diagnosis = "Genel sağlık durumu iyi, hafif mevsimsel tüy dökülmesi",
                TreatmentNotes = "Fiziksel muayene bulguları normal (38,4 °C). Omega-3 takviyesi önerildi, 14 gün sonraki karma aşı hatırlatıldı."
            }
        );

        await context.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserWithRoleAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Seed kullanıcı oluşturulamadı ({email}): {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static DateTime GetNextWeekday(DateTime start, DayOfWeek target)
    {
        int daysToAdd = ((int)target - (int)start.DayOfWeek + 7) % 7;
        return start.Date.AddDays(daysToAdd);
    }

    private static DateTime GetLastWeekday(DateTime start, DayOfWeek target)
    {
        int daysBack = ((int)start.DayOfWeek - (int)target + 7) % 7;
        return start.Date.AddDays(-daysBack);
    }
}
