using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Auth;
using ClinicAppointment.Api.DTOs.Doctors;
using ClinicAppointment.Api.DTOs.Specialties;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ClinicAppointment.Tests;

public sealed class DoctorPhotoUploadTests : IDisposable
{
    private readonly string _tempContentRoot = Path.Combine(
        Path.GetTempPath(),
        $"clinic_photo_tests_{Guid.NewGuid():N}");

    private sealed class PhotoUploadFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = $"PhotoUploadTests_{Guid.NewGuid()}";
        private readonly string _contentRoot;

        public PhotoUploadFactory(string contentRoot)
        {
            _contentRoot = contentRoot;
            Directory.CreateDirectory(contentRoot);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseContentRoot(_contentRoot);

            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=photo_test;Username=test",
                    ["Jwt:Key"] = "IntegrationTestJwtSecretKeyWithMoreThan32Chars!!",
                    ["Jwt:Issuer"] = "ClinicAppointment.Api",
                    ["Jwt:Audience"] = "ClinicAppointment.Client",
                    ["Jwt:ExpirationMinutes"] = "60",
                    ["Jwt:CookieName"] = "clinic_auth_token",
                    ["ClinicSettings:MaxBookingDaysAhead"] = "60",
                    ["ClinicSettings:CancelRescheduleCutoffHours"] = "2",
                    ["ClinicSettings:TimeZoneId"] = "UTC"
                });
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));
                services.RemoveAll(typeof(ApplicationDbContext));
                services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseInMemoryDatabase(_dbName));
            });
        }
    }

    private sealed record UploadPhotoResponse(string PhotoUrl);

    [Fact]
    public async Task UploadDoctorPhoto_AdminCanUploadAndServeImage_AndCreateDoctorWithReturnedPath()
    {
        await using var factory = new PhotoUploadFactory(_tempContentRoot);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

            var admin = new User
            {
                Id = Guid.NewGuid(),
                FullName = "Admin User",
                Email = "admin-photo@clinic.test",
                Role = UserRole.Admin,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            admin.PasswordHash = hasher.HashPassword(admin, "AdminPass123!");
            db.Users.Add(admin);
            await db.SaveChangesAsync();
        }

        var adminClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        var patientClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        Assert.Equal(HttpStatusCode.OK, (await adminClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "admin-photo@clinic.test",
            Password = "AdminPass123!"
        })).StatusCode);

        Assert.Equal(HttpStatusCode.Created, (await patientClient.PostAsJsonAsync("/api/auth/register", new RegisterPatientRequestDto
        {
            FullName = "Patient User",
            Email = "patient-photo@clinic.test",
            PhoneNumber = "+251911000999",
            DateOfBirth = new DateOnly(1995, 1, 1),
            Password = "PatientPass123!"
        })).StatusCode);

        var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        using (var patientForm = new MultipartFormDataContent())
        {
            var fileContent = new ByteArrayContent(pngBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            patientForm.Add(fileContent, "file", "avatar.png");

            var forbiddenResp = await patientClient.PostAsync("/api/doctors/photo", patientForm);
            Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);
        }

        using (var invalidForm = new MultipartFormDataContent())
        {
            var badContent = new ByteArrayContent("not-an-image"u8.ToArray());
            badContent.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
            invalidForm.Add(badContent, "file", "notes.txt");

            var badResp = await adminClient.PostAsync("/api/doctors/photo", invalidForm);
            Assert.Equal(HttpStatusCode.BadRequest, badResp.StatusCode);
        }

        string uploadedPath;
        using (var validForm = new MultipartFormDataContent())
        {
            var fileContent = new ByteArrayContent(pngBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            validForm.Add(fileContent, "file", "samuel.png");

            var uploadResp = await adminClient.PostAsync("/api/doctors/photo", validForm);
            Assert.Equal(HttpStatusCode.OK, uploadResp.StatusCode);

            var payload = await uploadResp.Content.ReadFromJsonAsync<UploadPhotoResponse>(
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
            Assert.NotNull(payload);
            Assert.StartsWith("/api/uploads/doctors/", payload.PhotoUrl);
            uploadedPath = payload.PhotoUrl;
        }

        var servedResp = await patientClient.GetAsync(uploadedPath);
        Assert.Equal(HttpStatusCode.OK, servedResp.StatusCode);
        Assert.Equal(pngBytes, await servedResp.Content.ReadAsByteArrayAsync());

        var specResp = await adminClient.PostAsJsonAsync("/api/specialties", new CreateSpecialtyRequestDto
        {
            Name = "Dermatology"
        });
        Assert.Equal(HttpStatusCode.Created, specResp.StatusCode);
        var specialty = await specResp.Content.ReadFromJsonAsync<SpecialtyResponseDto>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        var docResp = await adminClient.PostAsJsonAsync("/api/doctors", new CreateDoctorRequestDto
        {
            FullName = "Dr. Samuel Bekele",
            Email = "samuel-upload@clinic.test",
            Password = "Doc@2026Sam!",
            SpecialtyId = specialty!.SpecialtyId,
            PhotoUrl = uploadedPath
        });
        Assert.Equal(HttpStatusCode.Created, docResp.StatusCode);
        var doctor = await docResp.Content.ReadFromJsonAsync<DoctorDetailResponseDto>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Equal(uploadedPath, doctor!.PhotoUrl);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempContentRoot))
        {
            Directory.Delete(_tempContentRoot, recursive: true);
        }
    }
}
