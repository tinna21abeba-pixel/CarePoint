using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Data;

/// <summary>
/// Idempotently seeds initial medical specialties and doctor accounts on relational databases.
/// </summary>
public static class DbSeeder
{
    private sealed record SeedSpecialty(string Name, string Description);

    private sealed record SeedDoctor(
        string FullName,
        string Email,
        string Password,
        string SpecialtyName);

    private static readonly SeedSpecialty[] DefaultSpecialties =
    [
        new("Cardiology", "Heart and cardiovascular care"),
        new("Pediatrics", "Medical care for infants, children, and adolescents"),
        new("Neurology", "Brain, spinal cord, and nervous system care"),
        new("Dermatology", "Skin, hair, and nail care"),
        new("Orthopedics", "Bone, joint, ligament, and muscle care"),
        new("Gynecology", "Women's reproductive health care"),
        new("General Medicine", "Primary care and general medical consultations")
    ];

    private static readonly SeedDoctor[] DefaultDoctors =
    [
        new("Dr. Samuel Bekele", "samuel.bekele@example.com", "Doc@2026Sam!", "Cardiology"),
        new("Dr. Hana Tesfaye", "hana.tesfaye@example.com", "Doc@2026Han!", "Pediatrics"),
        new("Dr. Daniel Alemu", "daniel.alemu@example.com", "Doc@2026Dan!", "Neurology"),
        new("Dr. Meron Kebede", "meron.kebede@example.com", "Doc@2026Mer!", "Dermatology"),
        new("Dr. Yonas Girma", "yonas.girma@example.com", "Doc@2026Yon!", "Orthopedics"),
        new("Dr. Bethlehem Tadesse", "bethlehem.tadesse@example.com", "Doc@2026Bet!", "Gynecology"),
        new("Dr. Abel Getachew", "abel.getachew@example.com", "Doc@2026Abe!", "General Medicine")
    ];

    public static async Task SeedAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Skip seeding for non-relational test providers (e.g., EF Core InMemoryDatabase).
        if (!context.Database.IsRelational())
        {
            return;
        }

        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        await SeedSpecialtiesAndDoctorsAsync(context, passwordHasher, cancellationToken);
    }

    public static async Task SeedSpecialtiesAndDoctorsAsync(
        ApplicationDbContext context,
        IPasswordHasher<User> passwordHasher,
        CancellationToken cancellationToken = default)
    {
        var existingSpecialties = await context.Specialties
            .ToListAsync(cancellationToken);

        var specialtyByKey = existingSpecialties
            .ToDictionary(s => s.Name.Trim().ToLowerInvariant(), s => s);

        foreach (var item in DefaultSpecialties)
        {
            var key = item.Name.Trim().ToLowerInvariant();
            if (!specialtyByKey.TryGetValue(key, out var specialty))
            {
                specialty = new Specialty
                {
                    Id = Guid.NewGuid(),
                    Name = item.Name,
                    Description = item.Description,
                    IsActive = true
                };
                context.Specialties.Add(specialty);
                specialtyByKey[key] = specialty;
            }
            else if (!specialty.IsActive)
            {
                specialty.IsActive = true;
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        var seedEmails = DefaultDoctors
            .Select(d => d.Email.Trim().ToLowerInvariant())
            .ToList();

        var existingUsers = await context.Users
            .Include(u => u.Doctor)
            .Where(u => seedEmails.Contains(u.Email.ToLower()))
            .ToListAsync(cancellationToken);

        var usersByEmail = existingUsers
            .ToDictionary(u => u.Email.Trim().ToLowerInvariant(), u => u);

        var now = DateTime.UtcNow;

        foreach (var item in DefaultDoctors)
        {
            var normalizedEmail = item.Email.Trim().ToLowerInvariant();
            var specialty = specialtyByKey[item.SpecialtyName.Trim().ToLowerInvariant()];

            if (usersByEmail.TryGetValue(normalizedEmail, out var existingUser))
            {
                if (existingUser.Role == UserRole.Doctor && existingUser.Doctor is null)
                {
                    context.Doctors.Add(new Doctor
                    {
                        Id = Guid.NewGuid(),
                        UserId = existingUser.Id,
                        SpecialtyId = specialty.Id,
                        CreatedAt = now
                    });
                }

                continue;
            }

            var user = new User
            {
                Id = Guid.NewGuid(),
                FullName = item.FullName,
                Email = normalizedEmail,
                Role = UserRole.Doctor,
                IsActive = true,
                CreatedAt = now
            };
            user.PasswordHash = passwordHasher.HashPassword(user, item.Password);

            var doctor = new Doctor
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                SpecialtyId = specialty.Id,
                CreatedAt = now
            };

            context.Users.Add(user);
            context.Doctors.Add(doctor);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
