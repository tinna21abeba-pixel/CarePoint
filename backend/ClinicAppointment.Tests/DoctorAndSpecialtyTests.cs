using System.Security.Claims;
using ClinicAppointment.Api.Authorization;
using ClinicAppointment.Api.Controllers;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Doctors;
using ClinicAppointment.Api.DTOs.Specialties;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicAppointment.Tests;

public class DoctorAndSpecialtyTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _db;

    private readonly User _adminUser;
    private readonly User _receptionistUser;
    private readonly User _patientUser;

    public DoctorAndSpecialtyTests()
    {
        var dbName = $"DoctorSpecialtyTests_{Guid.NewGuid()}";
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(dbName));
        services.AddClinicAuthorization();
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<ISpecialtyService, SpecialtyService>();
        services.AddScoped<IDoctorService, DoctorService>();

        _serviceProvider = services.BuildServiceProvider();
        _db = _serviceProvider.GetRequiredService<ApplicationDbContext>();

        _adminUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Clinic Admin",
            Email = "admin@clinic.test",
            PasswordHash = "hash",
            Role = UserRole.Admin,
            IsActive = true
        };
        _receptionistUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Receptionist",
            Email = "reception@clinic.test",
            PasswordHash = "hash",
            Role = UserRole.Receptionist,
            IsActive = true
        };
        _patientUser = new User
        {
            Id = Guid.NewGuid(),
            FullName = "Patient",
            Email = "patient@clinic.test",
            PasswordHash = "hash",
            Role = UserRole.Patient,
            IsActive = true
        };

        _db.Users.AddRange(_adminUser, _receptionistUser, _patientUser);
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
        _serviceProvider.Dispose();
    }

    [Fact]
    public async Task Specialties_CreateUpdateAndDeactivateWhenInUse_WorksProperly()
    {
        var specialtiesController = CreateSpecialtiesController(_adminUser);
        var doctorsController = CreateDoctorsController(_adminUser);

        // 1. Create specialty
        var createResult = await specialtiesController.CreateSpecialty(new CreateSpecialtyRequestDto
        {
            Name = "Cardiology",
            Description = "Heart care"
        }, CancellationToken.None) as CreatedAtActionResult;

        Assert.NotNull(createResult);
        Assert.Equal(StatusCodes.Status201Created, createResult.StatusCode);
        var cardiology = Assert.IsType<SpecialtyResponseDto>(createResult.Value);
        Assert.True(cardiology.IsActive);

       
        var dupResult = await specialtiesController.CreateSpecialty(new CreateSpecialtyRequestDto
        {
            Name = "cardiology"
        }, CancellationToken.None) as ObjectResult;
        Assert.NotNull(dupResult);
        Assert.Equal(StatusCodes.Status409Conflict, dupResult.StatusCode);

     
        var updateResult = await specialtiesController.UpdateSpecialty(cardiology.SpecialtyId, new UpdateSpecialtyRequestDto
        {
            Name = "Cardiology & Vascular",
            Description = "Updated description"
        }, CancellationToken.None) as ObjectResult;
        Assert.NotNull(updateResult);
        Assert.Equal(StatusCodes.Status200OK, updateResult.StatusCode);
        var updated = Assert.IsType<SpecialtyResponseDto>(updateResult.Value);
        Assert.Equal("Cardiology & Vascular", updated.Name);

      
        var docCreate = await doctorsController.CreateDoctor(new CreateDoctorRequestDto
        {
            FullName = "Dr. Heart",
            Email = "dr.heart@clinic.test",
            PhoneNumber = "+15551111",
            Password = "DocPass123!",
            SpecialtyId = cardiology.SpecialtyId,
            Bio = "Cardiologist"
        }, CancellationToken.None) as CreatedAtActionResult;
        Assert.NotNull(docCreate);

       
        var deleteInUse = await specialtiesController.DeleteSpecialty(cardiology.SpecialtyId, CancellationToken.None) as OkObjectResult;
        Assert.NotNull(deleteInUse);
        var deactivatedEntity = await _db.Specialties.AsNoTracking().FirstOrDefaultAsync(s => s.Id == cardiology.SpecialtyId);
        Assert.NotNull(deactivatedEntity);
        Assert.False(deactivatedEntity.IsActive);

       
        var inactiveSpecialtyReject = await doctorsController.CreateDoctor(new CreateDoctorRequestDto
        {
            FullName = "Dr. Blocked",
            Email = "dr.blocked@clinic.test",
            Password = "DocPass123!",
            SpecialtyId = cardiology.SpecialtyId
        }, CancellationToken.None) as ObjectResult;
        Assert.NotNull(inactiveSpecialtyReject);
        Assert.Equal(StatusCodes.Status400BadRequest, inactiveSpecialtyReject.StatusCode);

       
        var unusedCreate = await specialtiesController.CreateSpecialty(new CreateSpecialtyRequestDto
        {
            Name = "Temporary Specialty"
        }, CancellationToken.None) as CreatedAtActionResult;
        var unused = Assert.IsType<SpecialtyResponseDto>(unusedCreate!.Value);
        var deleteUnused = await specialtiesController.DeleteSpecialty(unused.SpecialtyId, CancellationToken.None) as OkObjectResult;
        Assert.NotNull(deleteUnused);
        Assert.False(await _db.Specialties.AnyAsync(s => s.Id == unused.SpecialtyId));
    }

    [Fact]
    public async Task Doctors_CreateUpdateSearchFilterAndViewDetails_WorksProperly()
    {
        var specialtiesController = CreateSpecialtiesController(_adminUser);
        var adminDoctorsController = CreateDoctorsController(_adminUser);

        var card = Assert.IsType<SpecialtyResponseDto>((await specialtiesController.CreateSpecialty(
            new CreateSpecialtyRequestDto { Name = "Cardiology" }, CancellationToken.None) as CreatedAtActionResult)!.Value);
        var peds = Assert.IsType<SpecialtyResponseDto>((await specialtiesController.CreateSpecialty(
            new CreateSpecialtyRequestDto { Name = "Pediatrics" }, CancellationToken.None) as CreatedAtActionResult)!.Value);

        var doc1 = Assert.IsType<DoctorDetailResponseDto>((await adminDoctorsController.CreateDoctor(new CreateDoctorRequestDto
        {
            FullName = "Dr. Hana Tesfaye",
            Email = "hana@clinic.test",
            PhoneNumber = "+251911000001",
            Password = "DocPass123!",
            SpecialtyId = card.SpecialtyId,
            Bio = "Senior cardiologist"
        }, CancellationToken.None) as CreatedAtActionResult)!.Value);

        var doc2 = Assert.IsType<DoctorDetailResponseDto>((await adminDoctorsController.CreateDoctor(new CreateDoctorRequestDto
        {
            FullName = "Dr. Dawit Bekele",
            Email = "dawit@clinic.test",
            PhoneNumber = "+251911000002",
            Password = "DocPass123!",
            SpecialtyId = peds.SpecialtyId,
            Bio = "Pediatrician"
        }, CancellationToken.None) as CreatedAtActionResult)!.Value);

     
        var doc1User = await _db.Users.AsNoTracking().FirstAsync(u => u.Id == doc1.UserId);
        Assert.NotEqual("DocPass123!", doc1User.PasswordHash);

     
        var publicDoctorsController = CreateDoctorsController(_patientUser);
        var byName = Assert.IsAssignableFrom<IReadOnlyList<DoctorSummaryResponseDto>>(
            ((await publicDoctorsController.SearchDoctors(name: "hana")) as ObjectResult)!.Value);
        Assert.Single(byName);
        Assert.Equal("Dr. Hana Tesfaye", byName[0].FullName);

     
        var bySpecialty = Assert.IsAssignableFrom<IReadOnlyList<DoctorSummaryResponseDto>>(
            ((await publicDoctorsController.SearchDoctors(specialtyId: peds.SpecialtyId)) as ObjectResult)!.Value);
        Assert.Single(bySpecialty);
        Assert.Equal("Dr. Dawit Bekele", bySpecialty[0].FullName);

        // View details hides private Email/PhoneNumber for Patient, shows for Admin
        var patientView = Assert.IsType<DoctorDetailResponseDto>(
            ((await publicDoctorsController.GetDoctorById(doc1.DoctorId, CancellationToken.None)) as ObjectResult)!.Value);
        Assert.Null(patientView.Email);
        Assert.Null(patientView.PhoneNumber);

        var adminView = Assert.IsType<DoctorDetailResponseDto>(
            ((await adminDoctorsController.GetDoctorById(doc1.DoctorId, CancellationToken.None)) as ObjectResult)!.Value);
        Assert.Equal("hana@clinic.test", adminView.Email);

        var doc1Controller = CreateDoctorsController(doc1User);
        var ownUpdate = await doc1Controller.UpdateDoctor(doc1.DoctorId, new UpdateDoctorRequestDto
        {
            FullName = "Dr. Hana T.",
            PhoneNumber = "+251911000099",
            Bio = "Updated bio"
        }, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status200OK, ownUpdate!.StatusCode);

        var forbiddenSpecialtyChange = await doc1Controller.UpdateDoctor(doc1.DoctorId, new UpdateDoctorRequestDto
        {
            FullName = "Dr. Hana T.",
            SpecialtyId = peds.SpecialtyId
        }, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status403Forbidden, forbiddenSpecialtyChange!.StatusCode);

        var forbiddenOtherDoctor = await doc1Controller.UpdateDoctor(doc2.DoctorId, new UpdateDoctorRequestDto
        {
            FullName = "Hacked"
        }, CancellationToken.None) as ObjectResult;
        Assert.Equal(StatusCodes.Status403Forbidden, forbiddenOtherDoctor!.StatusCode);
 
        await adminDoctorsController.UpdateDoctor(doc2.DoctorId, new UpdateDoctorRequestDto
        {
            FullName = "Dr. Dawit Bekele",
            IsActive = false
        }, CancellationToken.None);

        var patientSearchAfterDeactivate = Assert.IsAssignableFrom<IReadOnlyList<DoctorSummaryResponseDto>>(
            ((await publicDoctorsController.SearchDoctors(includeInactive: true)) as ObjectResult)!.Value);
        Assert.Single(patientSearchAfterDeactivate);

        var adminSearchAll = Assert.IsAssignableFrom<IReadOnlyList<DoctorSummaryResponseDto>>(
            ((await adminDoctorsController.SearchDoctors(includeInactive: true)) as ObjectResult)!.Value);
        Assert.Equal(2, adminSearchAll.Count);
    }

    [Fact]
    public async Task OnlyAdmin_PassesSpecialtyAndDoctorCreationPolicies()
    {
        var scope = _serviceProvider.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();

        var adminPrincipal = CreatePrincipal(_adminUser);
        var receptionistPrincipal = CreatePrincipal(_receptionistUser);
        var patientPrincipal = CreatePrincipal(_patientUser);

        Assert.True((await auth.AuthorizeAsync(adminPrincipal, AuthorizationPolicies.CanManageSpecialties)).Succeeded);
        Assert.True((await auth.AuthorizeAsync(adminPrincipal, AuthorizationPolicies.CanManageDoctors)).Succeeded);

        Assert.False((await auth.AuthorizeAsync(receptionistPrincipal, AuthorizationPolicies.CanManageSpecialties)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(receptionistPrincipal, AuthorizationPolicies.CanManageDoctors)).Succeeded);

        Assert.False((await auth.AuthorizeAsync(patientPrincipal, AuthorizationPolicies.CanManageSpecialties)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(patientPrincipal, AuthorizationPolicies.CanManageDoctors)).Succeeded);
    }

    private SpecialtiesController CreateSpecialtiesController(User user)
    {
        var scope = _serviceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ISpecialtyService>();
        return new SpecialtiesController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = CreatePrincipal(user) }
            }
        };
    }

    private DoctorsController CreateDoctorsController(User user)
    {
        var scope = _serviceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IDoctorService>();
        return new DoctorsController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = CreatePrincipal(user) }
            }
        };
    }

    private static ClaimsPrincipal CreatePrincipal(User user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }
}
