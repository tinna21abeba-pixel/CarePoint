using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Appointments;
using ClinicAppointment.Api.DTOs.AuditLogs;
using ClinicAppointment.Api.DTOs.Auth;
using ClinicAppointment.Api.DTOs.Availability;
using ClinicAppointment.Api.DTOs.Doctors;
using ClinicAppointment.Api.DTOs.Notifications;
using ClinicAppointment.Api.DTOs.Patients;
using ClinicAppointment.Api.DTOs.Reports;
using ClinicAppointment.Api.DTOs.Schedules;
using ClinicAppointment.Api.DTOs.Specialties;
using ClinicAppointment.Api.DTOs.Staff;
using ClinicAppointment.Api.DTOs.VisitNotes;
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

public class BackendIntegrationTests
{
    private sealed class ClinicApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = $"IntegrationTests_{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");

            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=integration_test;Username=test",
                    ["Jwt:Key"] = "IntegrationTestJwtSecretKeyWithMoreThan32Chars!!",
                    ["Jwt:Issuer"] = "ClinicAppointment.Api",
                    ["Jwt:Audience"] = "ClinicAppointment.Client",
                    ["Jwt:ExpirationMinutes"] = "60",
                    ["Jwt:CookieName"] = "clinic_auth_token",
                    ["ClinicSettings:MaxBookingDaysAhead"] = "60",
                    ["ClinicSettings:CancelRescheduleCutoffHours"] = "2",
                    ["ClinicSettings:TimeZoneId"] = "UTC",
                    ["Notifications:EnableEmail"] = "true",
                    ["Notifications:EnableSms"] = "true",
                    ["Notifications:SmsProvider"] = "Simulated"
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

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task SwaggerJson_DocumentsAllCoreControllers()
    {
        await using var factory = new ClinicApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("/api/Auth/register", body);
        Assert.Contains("/api/Patients/me", body);
        Assert.Contains("/api/Specialties", body);
        Assert.Contains("/api/Doctors", body);
        Assert.Contains("/api/Appointments", body);
        Assert.Contains("/api/visit-notes/me", body);
        Assert.Contains("/api/Notifications/me", body);
        Assert.Contains("/api/audit-logs", body);
        Assert.Contains("/api/Reports/summary", body);
        Assert.Contains("/api/Staff", body);
    }

    [Fact]
    public async Task EndToEndHttpWorkflow_EnforcesAuthValidationRolesAndDeactivation()
    {
        await using var factory = new ClinicApiFactory();

        // Seed initial Admin user directly in the test database
        Guid adminUserId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
            var admin = new User
            {
                Id = Guid.NewGuid(),
                FullName = "System Admin",
                Email = "admin@clinic.test",
                Role = UserRole.Admin,
                IsActive = true
            };
            admin.PasswordHash = hasher.HashPassword(admin, "AdminPass123!");
            db.Users.Add(admin);
            await db.SaveChangesAsync();
            adminUserId = admin.Id;
        }

        using var anonClient = CreateCookieClient(factory);
        using var adminClient = CreateCookieClient(factory);
        using var doctorClient = CreateCookieClient(factory);
        using var receptionistClient = CreateCookieClient(factory);
        using var patientClient = CreateCookieClient(factory);

        // 1. Anonymous caller gets 401 JSON message
        var unauthResponse = await anonClient.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthResponse.StatusCode);
        Assert.Contains("Authentication is required", await unauthResponse.Content.ReadAsStringAsync());

        // 2. Weak password fails validation (400 Bad Request)
        var weakReg = await patientClient.PostAsJsonAsync("/api/auth/register", new RegisterPatientRequestDto
        {
            FullName = "Test Patient",
            Email = "patient@clinic.test",
            PhoneNumber = "+251911223344",
            DateOfBirth = new DateOnly(1995, 5, 10),
            Gender = Gender.Female,
            Password = "weak"
        });
        Assert.Equal(HttpStatusCode.BadRequest, weakReg.StatusCode);

        // 3. Patient self-registration issues httpOnly cookie; /me works; logout clears cookie
        var regResp = await patientClient.PostAsJsonAsync("/api/auth/register", new RegisterPatientRequestDto
        {
            FullName = "Hanna Patient",
            Email = "hanna@clinic.test",
            PhoneNumber = "+251911223344",
            DateOfBirth = new DateOnly(1995, 5, 10),
            Gender = Gender.Female,
            Password = "PatientPass123!"
        });
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);
        var setCookie = string.Join(";", regResp.Headers.GetValues("Set-Cookie"));
        Assert.Contains("clinic_auth_token=", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);

        Assert.Equal(HttpStatusCode.OK, (await patientClient.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await patientClient.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await patientClient.GetAsync("/api/auth/me")).StatusCode);

        // Log patient back in
        var patientLogin = await patientClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "hanna@clinic.test",
            Password = "PatientPass123!"
        });
        Assert.Equal(HttpStatusCode.OK, patientLogin.StatusCode);

        // 4. Admin logs in, creates Receptionist, Specialty, and Doctor; Admin is denied visit notes (403)
        var adminLogin = await adminClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "admin@clinic.test",
            Password = "AdminPass123!"
        });
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);

        var recCreateResp = await adminClient.PostAsJsonAsync("/api/staff", new CreateStaffRequestDto
        {
            FullName = "Front Desk",
            Email = "frontdesk@clinic.test",
            PhoneNumber = "+251911000111",
            Password = "StaffPass123!",
            Role = UserRole.Receptionist
        });
        Assert.Equal(HttpStatusCode.Created, recCreateResp.StatusCode);
        var recAccount = (await recCreateResp.Content.ReadFromJsonAsync<StaffAccountResponseDto>(JsonOptions))!;

        var specResp = await adminClient.PostAsJsonAsync("/api/specialties", new CreateSpecialtyRequestDto
        {
            Name = "Cardiology",
            Description = "Heart and vascular care"
        });
        Assert.Equal(HttpStatusCode.Created, specResp.StatusCode);
        var specialty = (await specResp.Content.ReadFromJsonAsync<SpecialtyResponseDto>(JsonOptions))!;

        var docResp = await adminClient.PostAsJsonAsync("/api/doctors", new CreateDoctorRequestDto
        {
            FullName = "Dr. Dawit",
            Email = "dawit@clinic.test",
            PhoneNumber = "+251911000222",
            Password = "DoctorPass123!",
            SpecialtyId = specialty.SpecialtyId,
            Bio = "Cardiologist"
        });
        Assert.Equal(HttpStatusCode.Created, docResp.StatusCode);
        var doctor = (await docResp.Content.ReadFromJsonAsync<DoctorDetailResponseDto>(JsonOptions))!;

        var adminVisitNotesDeny = await adminClient.GetAsync("/api/visit-notes/me");
        Assert.Equal(HttpStatusCode.Forbidden, adminVisitNotesDeny.StatusCode);
        Assert.Contains("Access denied", await adminVisitNotesDeny.Content.ReadAsStringAsync());

        // 5. Doctor logs in and adds a Monday schedule
        Assert.Equal(HttpStatusCode.OK, (await doctorClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "dawit@clinic.test",
            Password = "DoctorPass123!"
        })).StatusCode);

        var schedResp = await doctorClient.PostAsJsonAsync($"/api/doctors/{doctor.DoctorId}/schedules", new UpsertDoctorScheduleRequestDto
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(12, 0),
            AppointmentDuration = 30,
            IsActive = true
        });
        Assert.Equal(HttpStatusCode.Created, schedResp.StatusCode);

        // 6. Patient searches doctors, checks available slots, books an appointment, and is denied admin/staff routes
        var searchDocs = await patientClient.GetFromJsonAsync<List<DoctorSummaryResponseDto>>(
            $"/api/doctors?name=dawit&specialtyId={specialty.SpecialtyId}", JsonOptions);
        Assert.Single(searchDocs!);

        var todayUtc = DateOnly.FromDateTime(DateTime.UtcNow);
        var daysUntilMonday = ((int)DayOfWeek.Monday - (int)todayUtc.DayOfWeek + 7) % 7;
        if (daysUntilMonday == 0)
        {
            daysUntilMonday = 7;
        }

        var nextMonday = todayUtc.AddDays(daysUntilMonday).ToString("yyyy-MM-dd");
        var slots = await patientClient.GetFromJsonAsync<AvailableSlotsResponseDto>(
            $"/api/doctors/{doctor.DoctorId}/available-slots?date={nextMonday}", JsonOptions);
        Assert.Equal(6, slots!.Slots.Count);

        var chosenSlot = slots.Slots[0].StartTimeUtc;
        var bookResp = await patientClient.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequestDto
        {
            DoctorId = doctor.DoctorId,
            StartTimeUtc = chosenSlot,
            VisitReason = "Chest checkup"
        });
        Assert.Equal(HttpStatusCode.Created, bookResp.StatusCode);
        var booked = (await bookResp.Content.ReadFromJsonAsync<AppointmentResponseDto>(JsonOptions))!;

        Assert.Equal(HttpStatusCode.Forbidden, (await patientClient.GetAsync("/api/reports/summary")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await patientClient.GetAsync("/api/audit-logs")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await patientClient.GetAsync("/api/staff")).StatusCode);

        // 7. Receptionist logs in, registers walk-in, checks in booked patient, and is denied visit notes & admin routes
        Assert.Equal(HttpStatusCode.OK, (await receptionistClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = "frontdesk@clinic.test",
            Password = "StaffPass123!"
        })).StatusCode);

        var walkInResp = await receptionistClient.PostAsJsonAsync("/api/patients/walk-in", new RegisterWalkInPatientRequestDto
        {
            FullName = "Walk-in Abebe",
            PhoneNumber = "+251911333444"
        });
        Assert.Equal(HttpStatusCode.Created, walkInResp.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await receptionistClient.PostAsync($"/api/appointments/{booked.AppointmentId}/check-in", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await receptionistClient.GetAsync("/api/visit-notes/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await receptionistClient.GetAsync("/api/reports/summary")).StatusCode);

        // 8. Doctor completes appointment and writes visit note
        Assert.Equal(HttpStatusCode.OK, (await doctorClient.PostAsync($"/api/appointments/{booked.AppointmentId}/complete", null)).StatusCode);

        var noteResp = await doctorClient.PostAsJsonAsync("/api/visit-notes", new CreateVisitNoteRequestDto
        {
            AppointmentId = booked.AppointmentId,
            Note = "ECG normal. Recommend regular exercise."
        });
        Assert.Equal(HttpStatusCode.Created, noteResp.StatusCode);

        // 9. Patient reads their visit note and notifications
        var patientNote = await patientClient.GetFromJsonAsync<VisitNoteResponseDto>(
            $"/api/visit-notes/by-appointment/{booked.AppointmentId}", JsonOptions);
        Assert.Equal("ECG normal. Recommend regular exercise.", patientNote!.Note);

        var patientNotifs = await patientClient.GetFromJsonAsync<List<NotificationResponseDto>>(
            "/api/notifications/me", JsonOptions);
        Assert.NotEmpty(patientNotifs!);

        // 10. Admin views reports & audit logs, disables receptionist, and cannot disable self
        var fromDate = todayUtc.AddDays(-7).ToString("yyyy-MM-dd");
        var toDate = todayUtc.AddDays(14).ToString("yyyy-MM-dd");
        var report = await adminClient.GetFromJsonAsync<ClinicReportSummaryDto>(
            $"/api/reports/summary?fromDate={fromDate}&toDate={toDate}", JsonOptions);
        Assert.Equal(1, report!.TotalAppointments);
        Assert.Equal(1, report.CompletedAppointments);
        Assert.Equal(2, report.NewPatientsCount); // Hanna + Walk-in Abebe

        var logs = await adminClient.GetFromJsonAsync<PagedResultDto<AuditLogItemDto>>("/api/audit-logs", JsonOptions);
        Assert.True(logs!.TotalCount > 0);

        var selfDisableResp = await adminClient.PatchAsJsonAsync($"/api/staff/{adminUserId}/status", new UpdateUserStatusRequestDto { IsActive = false });
        Assert.Equal(HttpStatusCode.BadRequest, selfDisableResp.StatusCode);

        var disableRecResp = await adminClient.PatchAsJsonAsync($"/api/staff/{recAccount.UserId}/status", new UpdateUserStatusRequestDto { IsActive = false });
        Assert.Equal(HttpStatusCode.OK, disableRecResp.StatusCode);

        // Disabled receptionist's existing JWT cookie is immediately rejected on next request (401)
        var disabledRecCall = await receptionistClient.PostAsJsonAsync("/api/patients/walk-in", new RegisterWalkInPatientRequestDto
        {
            FullName = "Should Fail",
            PhoneNumber = "+251911000000"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, disabledRecCall.StatusCode);
    }

    private static HttpClient CreateCookieClient(ClinicApiFactory factory)
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
    }
}
