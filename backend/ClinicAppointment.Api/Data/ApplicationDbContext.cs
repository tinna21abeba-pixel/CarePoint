using ClinicAppointment.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Data;

/// <summary>
/// Central Entity Framework Core database context for the Clinic Appointment System.
/// Maps domain entities to PostgreSQL tables, column types, indexes, and delete behaviors.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Dependent> Dependents => Set<Dependent>();
    public DbSet<DoctorSchedule> DoctorSchedules => Set<DoctorSchedule>();
    public DbSet<DoctorDayOff> DoctorDaysOff => Set<DoctorDayOff>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<VisitNote> VisitNotes => Set<VisitNote>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureUser(modelBuilder);
        ConfigurePatient(modelBuilder);
        ConfigureSpecialty(modelBuilder);
        ConfigureDoctor(modelBuilder);
        ConfigureDependent(modelBuilder);
        ConfigureDoctorSchedule(modelBuilder);
        ConfigureDoctorDayOff(modelBuilder);
        ConfigureAppointment(modelBuilder);
        ConfigureVisitNote(modelBuilder);
        ConfigureNotification(modelBuilder);
        ConfigureAuditLog(modelBuilder);
    }

    private static void ConfigureUser(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Id).HasColumnType("uuid");
            entity.Property(u => u.FullName).IsRequired().HasMaxLength(150);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(255);
            entity.Property(u => u.PasswordHash).IsRequired().HasColumnType("text");
            entity.Property(u => u.PhoneNumber).HasMaxLength(30);
            entity.Property(u => u.Role).IsRequired().HasConversion<string>().HasMaxLength(30);
            entity.Property(u => u.IsActive).IsRequired().HasDefaultValue(true);
            entity.Property(u => u.CreatedAt).IsRequired().HasColumnType("timestamptz");

            entity.HasIndex(u => u.Email).IsUnique();
        });
    }

    private static void ConfigurePatient(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnType("uuid");
            entity.Property(p => p.UserId).HasColumnType("uuid");
            entity.Property(p => p.FullName).HasMaxLength(150);
            entity.Property(p => p.PhoneNumber).HasMaxLength(30);
            entity.Property(p => p.DateOfBirth).HasColumnType("date");
            entity.Property(p => p.Gender).HasConversion<string>().HasMaxLength(30);
            entity.Property(p => p.CreatedAt).IsRequired().HasColumnType("timestamptz");

            // Nullable unique index: PostgreSQL allows multiple NULLs for walk-in and dependent patients.
            entity.HasIndex(p => p.UserId).IsUnique();

            entity.HasOne(p => p.User)
                .WithOne(u => u.Patient)
                .HasForeignKey<Patient>(p => p.UserId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureSpecialty(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Specialty>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Id).HasColumnType("uuid");
            entity.Property(s => s.Name).IsRequired().HasMaxLength(100);
            entity.Property(s => s.Description).HasColumnType("text");
            entity.Property(s => s.IsActive).IsRequired().HasDefaultValue(true);

            entity.HasIndex(s => s.Name).IsUnique();
        });
    }

    private static void ConfigureDoctor(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.HasKey(d => d.Id);

            entity.Property(d => d.Id).HasColumnType("uuid");
            entity.Property(d => d.UserId).IsRequired().HasColumnType("uuid");
            entity.Property(d => d.SpecialtyId).IsRequired().HasColumnType("uuid");
            entity.Property(d => d.Bio).HasColumnType("text");
            entity.Property(d => d.PhotoUrl).HasColumnType("text");
            entity.Property(d => d.CreatedAt).IsRequired().HasColumnType("timestamptz");

            entity.HasIndex(d => d.UserId).IsUnique();

            entity.HasOne(d => d.User)
                .WithOne(u => u.Doctor)
                .HasForeignKey<Doctor>(d => d.UserId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.Specialty)
                .WithMany(s => s.Doctors)
                .HasForeignKey(d => d.SpecialtyId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureDependent(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Dependent>(entity =>
        {
            entity.HasKey(d => d.Id);

            entity.Property(d => d.Id).HasColumnType("uuid");
            entity.Property(d => d.GuardianPatientId).IsRequired().HasColumnType("uuid");
            entity.Property(d => d.DependentPatientId).IsRequired().HasColumnType("uuid");
            entity.Property(d => d.Relationship).IsRequired().HasMaxLength(50);
            entity.Property(d => d.CreatedAt).IsRequired().HasColumnType("timestamptz");

            entity.HasIndex(d => new { d.GuardianPatientId, d.DependentPatientId }).IsUnique();

            entity.HasOne(d => d.GuardianPatient)
                .WithMany(p => p.Dependents)
                .HasForeignKey(d => d.GuardianPatientId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.DependentPatient)
                .WithMany(p => p.Guardians)
                .HasForeignKey(d => d.DependentPatientId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureDoctorSchedule(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DoctorSchedule>(entity =>
        {
            entity.HasKey(ds => ds.Id);

            entity.Property(ds => ds.Id).HasColumnType("uuid");
            entity.Property(ds => ds.DoctorId).IsRequired().HasColumnType("uuid");
            entity.Property(ds => ds.DayOfWeek).IsRequired().HasColumnType("integer");
            entity.Property(ds => ds.StartTime).IsRequired().HasColumnType("time");
            entity.Property(ds => ds.EndTime).IsRequired().HasColumnType("time");
            entity.Property(ds => ds.AppointmentDuration).IsRequired();
            entity.Property(ds => ds.IsActive).IsRequired().HasDefaultValue(true);

            entity.HasIndex(ds => new { ds.DoctorId, ds.DayOfWeek });

            entity.HasOne(ds => ds.Doctor)
                .WithMany(d => d.Schedules)
                .HasForeignKey(ds => ds.DoctorId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureDoctorDayOff(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DoctorDayOff>(entity =>
        {
            entity.HasKey(ddo => ddo.Id);

            entity.Property(ddo => ddo.Id).HasColumnType("uuid");
            entity.Property(ddo => ddo.DoctorId).IsRequired().HasColumnType("uuid");
            entity.Property(ddo => ddo.StartDate).IsRequired().HasColumnType("date");
            entity.Property(ddo => ddo.EndDate).IsRequired().HasColumnType("date");
            entity.Property(ddo => ddo.Reason).HasMaxLength(250);
            entity.Property(ddo => ddo.CreatedAt).IsRequired().HasColumnType("timestamptz");

            entity.HasIndex(ddo => new { ddo.DoctorId, ddo.StartDate, ddo.EndDate });

            entity.HasOne(ddo => ddo.Doctor)
                .WithMany(d => d.DaysOff)
                .HasForeignKey(ddo => ddo.DoctorId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureAppointment(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Id).HasColumnType("uuid");
            entity.Property(a => a.PatientId).IsRequired().HasColumnType("uuid");
            entity.Property(a => a.DoctorId).IsRequired().HasColumnType("uuid");
            entity.Property(a => a.StartTime).IsRequired().HasColumnType("timestamptz");
            entity.Property(a => a.EndTime).IsRequired().HasColumnType("timestamptz");
            entity.Property(a => a.Status).IsRequired().HasConversion<string>().HasMaxLength(30);
            entity.Property(a => a.VisitReason).HasColumnType("text");
            entity.Property(a => a.CancellationReason).HasColumnType("text");
            entity.Property(a => a.RescheduledFromId).HasColumnType("uuid");
            entity.Property(a => a.CreatedAt).IsRequired().HasColumnType("timestamptz");

            // Prevent simultaneous double-booking for active appointments while allowing cancelled slots to be rebooked.
            entity.HasIndex(a => new { a.DoctorId, a.StartTime })
                .IsUnique()
                .HasFilter("\"Status\" <> 'Cancelled'");

            entity.HasIndex(a => new { a.PatientId, a.StartTime });
            entity.HasIndex(a => a.RescheduledFromId).IsUnique();

            entity.HasOne(a => a.Patient)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PatientId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Doctor)
                .WithMany(d => d.Appointments)
                .HasForeignKey(a => a.DoctorId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.RescheduledFrom)
                .WithOne(a => a.RescheduledTo)
                .HasForeignKey<Appointment>(a => a.RescheduledFromId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureVisitNote(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<VisitNote>(entity =>
        {
            entity.HasKey(vn => vn.Id);

            entity.Property(vn => vn.Id).HasColumnType("uuid");
            entity.Property(vn => vn.AppointmentId).IsRequired().HasColumnType("uuid");
            entity.Property(vn => vn.DoctorId).IsRequired().HasColumnType("uuid");
            entity.Property(vn => vn.PatientId).IsRequired().HasColumnType("uuid");
            entity.Property(vn => vn.Note).IsRequired().HasColumnType("text");
            entity.Property(vn => vn.CreatedAt).IsRequired().HasColumnType("timestamptz");
            entity.Property(vn => vn.UpdatedAt).HasColumnType("timestamptz");

            entity.HasIndex(vn => vn.AppointmentId).IsUnique();

            entity.HasOne(vn => vn.Appointment)
                .WithOne(a => a.VisitNote)
                .HasForeignKey<VisitNote>(vn => vn.AppointmentId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(vn => vn.Doctor)
                .WithMany(d => d.VisitNotes)
                .HasForeignKey(vn => vn.DoctorId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(vn => vn.Patient)
                .WithMany(p => p.VisitNotes)
                .HasForeignKey(vn => vn.PatientId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureNotification(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(n => n.Id);

            entity.Property(n => n.Id).HasColumnType("uuid");
            entity.Property(n => n.PatientId).IsRequired().HasColumnType("uuid");
            entity.Property(n => n.AppointmentId).IsRequired().HasColumnType("uuid");
            entity.Property(n => n.Type).IsRequired().HasConversion<string>().HasMaxLength(40);
            entity.Property(n => n.Channel).IsRequired().HasConversion<string>().HasMaxLength(20);
            entity.Property(n => n.Message).IsRequired().HasColumnType("text");
            entity.Property(n => n.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
            entity.Property(n => n.ScheduledAt).HasColumnType("timestamptz");
            entity.Property(n => n.SentAt).HasColumnType("timestamptz");
            entity.Property(n => n.CreatedAt).IsRequired().HasColumnType("timestamptz");

            entity.HasIndex(n => n.AppointmentId);
            entity.HasIndex(n => new { n.PatientId, n.Status });

            entity.HasOne(n => n.Patient)
                .WithMany(p => p.Notifications)
                .HasForeignKey(n => n.PatientId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(n => n.Appointment)
                .WithMany(a => a.Notifications)
                .HasForeignKey(n => n.AppointmentId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureAuditLog(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(al => al.Id);

            entity.Property(al => al.Id).HasColumnType("uuid");
            entity.Property(al => al.UserId).HasColumnType("uuid");
            entity.Property(al => al.Action).IsRequired().HasMaxLength(100);
            entity.Property(al => al.EntityName).IsRequired().HasMaxLength(100);
            entity.Property(al => al.EntityId).HasColumnType("uuid");
            entity.Property(al => al.CreatedAt).IsRequired().HasColumnType("timestamptz");
            entity.Property(al => al.Details).HasColumnType("jsonb");

            entity.HasIndex(al => new { al.UserId, al.CreatedAt });
            entity.HasIndex(al => new { al.EntityName, al.EntityId });

            entity.HasOne(al => al.User)
                .WithMany(u => u.AuditLogs)
                .HasForeignKey(al => al.UserId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
