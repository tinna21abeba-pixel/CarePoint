using System.Text.Json;
using ClinicAppointment.Api.Data;
using ClinicAppointment.Api.DTOs.Auth;
using ClinicAppointment.Api.Models;
using ClinicAppointment.Api.Models.Enums;
using ClinicAppointment.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicAppointment.Api.Services;

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly ITokenService _tokenService;

    public AuthService(
        ApplicationDbContext context,
        IPasswordHasher<User> passwordHasher,
        ITokenService tokenService)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<AuthOperationResult> RegisterPatientAsync(
        RegisterPatientRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        var todayUtc = DateOnly.FromDateTime(DateTime.UtcNow);

        if (request.DateOfBirth >= todayUtc || request.DateOfBirth < todayUtc.AddYears(-130))
        {
            return AuthOperationResult.Failure(
                StatusCodes.Status400BadRequest,
                "Date of birth must be a valid past date.");
        }

        var emailExists = await _context.Users
            .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (emailExists)
        {
            return AuthOperationResult.Failure(
                StatusCodes.Status409Conflict,
                "An account with this email already exists.");
        }

        var now = DateTime.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            PhoneNumber = request.PhoneNumber.Trim(),
            Role = UserRole.Patient,
            IsActive = true,
            CreatedAt = now
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
            CreatedAt = now
        };

        var auditLog = CreateAuditLog(
            user.Id,
            "PatientRegistered",
            nameof(User),
            user.Id,
            new { email = user.Email, patientId = patient.Id },
            now);

        await using var transaction = _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync(cancellationToken)
            : null;
        _context.Users.Add(user);
        _context.Patients.Add(patient);
        _context.AuditLogs.Add(auditLog);
        await _context.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        var tokenResult = _tokenService.GenerateToken(user);
        var response = new AuthResponseDto
        {
            UserId = user.Id,
            PatientId = patient.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            ExpiresAtUtc = tokenResult.ExpiresAtUtc,
            Message = "Patient registered successfully."
        };

        return AuthOperationResult.Success(
            StatusCodes.Status201Created,
            response,
            tokenResult.Token,
            tokenResult.ExpiresAtUtc);
    }

    public async Task<AuthOperationResult> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(request.Email);
        var now = DateTime.UtcNow;

        var user = await _context.Users
            .Include(u => u.Patient)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (user is null)
        {
            _context.AuditLogs.Add(CreateAuditLog(
                null,
                "LoginFailed",
                nameof(User),
                null,
                new { email = normalizedEmail, reason = "UnknownEmail" },
                now));
            await _context.SaveChangesAsync(cancellationToken);

            return AuthOperationResult.Failure(
                StatusCodes.Status401Unauthorized,
                "Invalid email or password.");
        }

        var verificationResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            _context.AuditLogs.Add(CreateAuditLog(
                user.Id,
                "LoginFailed",
                nameof(User),
                user.Id,
                new { reason = "InvalidPassword" },
                now));
            await _context.SaveChangesAsync(cancellationToken);

            return AuthOperationResult.Failure(
                StatusCodes.Status401Unauthorized,
                "Invalid email or password.");
        }

        if (!user.IsActive)
        {
            _context.AuditLogs.Add(CreateAuditLog(
                user.Id,
                "LoginBlockedInactive",
                nameof(User),
                user.Id,
                new { role = user.Role.ToString() },
                now));
            await _context.SaveChangesAsync(cancellationToken);

            return AuthOperationResult.Failure(
                StatusCodes.Status403Forbidden,
                "This account is deactivated. Please contact the clinic administrator.");
        }

        if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
        }

        _context.AuditLogs.Add(CreateAuditLog(
            user.Id,
            "LoginSucceeded",
            nameof(User),
            user.Id,
            new { role = user.Role.ToString() },
            now));

        await _context.SaveChangesAsync(cancellationToken);

        var tokenResult = _tokenService.GenerateToken(user);
        var response = new AuthResponseDto
        {
            UserId = user.Id,
            PatientId = user.Patient?.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            ExpiresAtUtc = tokenResult.ExpiresAtUtc,
            Message = "Login successful."
        };

        return AuthOperationResult.Success(
            StatusCodes.Status200OK,
            response,
            tokenResult.Token,
            tokenResult.ExpiresAtUtc);
    }

    public async Task<CurrentUserResponseDto?> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId && u.IsActive)
            .Select(u => new CurrentUserResponseDto
            {
                UserId = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                PhoneNumber = u.PhoneNumber,
                Role = u.Role,
                IsActive = u.IsActive
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task RecordLogoutAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var userExists = await _context.Users
            .AnyAsync(u => u.Id == userId, cancellationToken);

        if (!userExists)
        {
            return;
        }

        _context.AuditLogs.Add(CreateAuditLog(
            userId,
            "Logout",
            nameof(User),
            userId,
            new { timestampUtc = DateTime.UtcNow },
            DateTime.UtcNow));

        await _context.SaveChangesAsync(cancellationToken);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static AuditLog CreateAuditLog(
        Guid? userId,
        string action,
        string entityName,
        Guid? entityId,
        object details,
        DateTime createdAtUtc)
    {
        return new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            CreatedAt = createdAtUtc,
            Details = JsonSerializer.Serialize(details)
        };
    }
}
