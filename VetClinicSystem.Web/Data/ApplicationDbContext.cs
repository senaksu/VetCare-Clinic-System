using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Web.Models.Entities;

namespace VetClinicSystem.Web.Data;

/// <summary>
/// ASP.NET Core Identity tablolarını ve Veteriner Kliniği domain varlıklarını yöneten EF Core veritabanı bağlamı.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicService> ClinicServices => Set<ClinicService>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<VeterinarianBlockedSlot> VeterinarianBlockedSlots => Set<VeterinarianBlockedSlot>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ExaminationNote> ExaminationNotes => Set<ExaminationNote>();

    /// <summary>
    /// Fluent API ile varlık ilişkilerini, benzersiz indeksleri, hassasiyet ayarlarını ve silme davranışlarını yapılandırır.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // 1-1: ApplicationUser <-> Veterinarian
        builder.Entity<Veterinarian>(entity =>
        {
            entity.HasIndex(v => v.UserId).IsUnique();

            entity.HasOne(v => v.User)
                  .WithOne(u => u.VeterinarianProfile)
                  .HasForeignKey<Veterinarian>(v => v.UserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.Clinic)
                  .WithMany(c => c.Veterinarians)
                  .HasForeignKey(v => v.ClinicId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // M-N: Veterinarian <-> ClinicService (bileşik birincil anahtar)
        builder.Entity<VeterinarianService>(entity =>
        {
            entity.HasKey(vs => new { vs.VeterinarianId, vs.ClinicServiceId });

            entity.HasOne(vs => vs.Veterinarian)
                  .WithMany(v => v.VeterinarianServices)
                  .HasForeignKey(vs => vs.VeterinarianId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(vs => vs.ClinicService)
                  .WithMany(cs => cs.VeterinarianServices)
                  .HasForeignKey(vs => vs.ClinicServiceId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // 1-N: Clinic -> ClinicService
        builder.Entity<ClinicService>(entity =>
        {
            entity.Property(cs => cs.Price).HasPrecision(18, 2);

            entity.HasOne(cs => cs.Clinic)
                  .WithMany(c => c.Services)
                  .HasForeignKey(cs => cs.ClinicId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // 1-N: Veterinarian -> VeterinarianAvailability
        builder.Entity<VeterinarianAvailability>(entity =>
        {
            entity.HasIndex(va => new { va.VeterinarianId, va.DayOfWeek });

            entity.HasOne(va => va.Veterinarian)
                  .WithMany(v => v.Availabilities)
                  .HasForeignKey(va => va.VeterinarianId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // 1-N: Veterinarian -> VeterinarianBlockedSlot (tarih bazlı saatlik izin/mola istisnaları)
        builder.Entity<VeterinarianBlockedSlot>(entity =>
        {
            entity.HasIndex(bs => new { bs.VeterinarianId, bs.BlockedDate });

            entity.HasOne(bs => bs.Veterinarian)
                  .WithMany(v => v.BlockedSlots)
                  .HasForeignKey(bs => bs.VeterinarianId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // 1-N: ApplicationUser (Owner) -> Pet
        builder.Entity<Pet>(entity =>
        {
            entity.Property(p => p.WeightKg).HasPrecision(5, 2);

            entity.HasOne(p => p.Owner)
                  .WithMany(u => u.Pets)
                  .HasForeignKey(p => p.OwnerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // 1-N: Pet -> VaccinationRecord & opsiyonel Veterinarian -> VaccinationRecord
        builder.Entity<VaccinationRecord>(entity =>
        {
            entity.HasIndex(vr => new { vr.PetId, vr.NextDueDate });

            entity.HasOne(vr => vr.Pet)
                  .WithMany(p => p.Vaccinations)
                  .HasForeignKey(vr => vr.PetId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(vr => vr.Veterinarian)
                  .WithMany()
                  .HasForeignKey(vr => vr.VeterinarianId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Randevu ilişkileri ve çakışma sorgularını hızlandıran birleşik indeks
        builder.Entity<Appointment>(entity =>
        {
            entity.Property(a => a.PriceSnapshot).HasPrecision(18, 2);
            entity.HasIndex(a => new { a.VeterinarianId, a.AppointmentDate, a.Status });

            entity.HasOne(a => a.Clinic)
                  .WithMany(c => c.Appointments)
                  .HasForeignKey(a => a.ClinicId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Pet)
                  .WithMany(p => p.Appointments)
                  .HasForeignKey(a => a.PetId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Veterinarian)
                  .WithMany(v => v.Appointments)
                  .HasForeignKey(a => a.VeterinarianId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.ClinicService)
                  .WithMany(cs => cs.Appointments)
                  .HasForeignKey(a => a.ClinicServiceId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // 1-1: Appointment <-> ExaminationNote
        builder.Entity<ExaminationNote>(entity =>
        {
            entity.HasIndex(en => en.AppointmentId).IsUnique();

            entity.HasOne(en => en.Appointment)
                  .WithOne(a => a.ExaminationNote)
                  .HasForeignKey<ExaminationNote>(en => en.AppointmentId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(en => en.Veterinarian)
                  .WithMany()
                  .HasForeignKey(en => en.VeterinarianId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
