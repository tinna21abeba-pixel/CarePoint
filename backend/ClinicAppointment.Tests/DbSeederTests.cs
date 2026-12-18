using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Tests;

public class DbSeederTests
{
    [Fact]
    public async Task SeedSpecialtiesAndDoctorsAsync_SeedsAllSevenSpecialtiesAndDoctorsIdempotently()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"DbSeederTests_{Guid.NewGuid()}")
            .Options;

        await using var context = new ApplicationDbContext(options);
        var hasher = new PasswordHasher<User>();

        await DbSeeder.SeedSpecialtiesAndDoctorsAsync(context, hasher);
        // Running a second time must not duplicate records or fail.
        await DbSeeder.SeedSpecialtiesAndDoctorsAsync(context, hasher);

        var specialties = await context.Specialties.OrderBy(s => s.Name).ToListAsync();
        Assert.Equal(7, specialties.Count);
        Assert.All(specialties, s => Assert.True(s.IsActive));

        var doctors = await context.Doctors
            .Include(d => d.User)
            .Include(d => d.Specialty)
            .ToListAsync();

        Assert.Equal(7, doctors.Count);
        Assert.All(doctors, d =>
        {
            Assert.Equal(UserRole.Doctor, d.User.Role);
            Assert.True(d.User.IsActive);
        });

        var samuel = doctors.Single(d => d.User.Email == "samuel.bekele@example.com");
        Assert.Equal("Dr. Samuel Bekele", samuel.User.FullName);
        Assert.Equal("Cardiology", samuel.Specialty.Name);
        Assert.Equal(
            PasswordVerificationResult.Success,
            hasher.VerifyHashedPassword(samuel.User, samuel.User.PasswordHash, "Doc@2026Sam!"));
    }
}
