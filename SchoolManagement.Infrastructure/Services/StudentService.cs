using System.Linq;
using System.Net.Mail;
using Microsoft.Data.SqlClient;
using SchoolManagement.Infrastructure.Security;

using Microsoft.EntityFrameworkCore;
using SchoolManagement.Application.Students.DTOs;
using SchoolManagement.Application.Students.Interfaces;
using SchoolManagement.Infrastructure.Persistence;
using SchoolManagement.Infrastructure.Persistence.Entities;

namespace SchoolManagement.Infrastructure.Services;

public sealed class StudentService : IStudentService
{
    private readonly SchoolPermissionGuard _permissionGuard;
    private readonly IDbContextFactory<SchoolDbContext> _dbFactory;

    public StudentService(
        IDbContextFactory<SchoolDbContext> dbFactory, SchoolPermissionGuard permissionGuard)
    {
        _permissionGuard = permissionGuard;
        _dbFactory = dbFactory;
    }

    public async Task<IReadOnlyList<StudentDto>> GetStudentsAsync(
        string? search = null)
    {
        await _permissionGuard.RequireAnyAsync("students.view", "students.create", "students.edit", "students.deactivate");
        await using var db = await _permissionGuard.CreateScopedAsync();

        var query = db.Students.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string keyword = search.Trim();

            query = query.Where(s =>
                s.StudentCode.Contains(keyword) ||
                s.FullName.Contains(keyword));
        }

        return await query
            .OrderBy(s => s.FullName)
            .Select(s => new StudentDto(
                s.StudentId,
                s.StudentCode,
                s.FullName,
                s.Gender,
                s.DateOfBirth,
                s.Phone,
                s.Email,
                s.Address,
                s.Status,
                s.PhotoPath
            ))
            .ToListAsync();
    }

    public async Task<StudentDto?> GetByIdAsync(int studentId)
    {
        await _permissionGuard.RequireAnyAsync("students.view", "students.create", "students.edit", "students.deactivate");
        await using var db = await _permissionGuard.CreateScopedAsync();

        return await db.Students
            .AsNoTracking()
            .Where(s => s.StudentId == studentId)
            .Select(s => new StudentDto(
                s.StudentId,
                s.StudentCode,
                s.FullName,
                s.Gender,
                s.DateOfBirth,
                s.Phone,
                s.Email,
                s.Address,
                s.Status,
                s.PhotoPath
            ))
            .FirstOrDefaultAsync();
    }

    public async Task<int> CreateAsync(
        SaveStudentRequest request)
    {
        await _permissionGuard.RequireAnyAsync("students.create");
        ValidateRequest(request);

        await using var db = await _permissionGuard.CreateScopedAsync();

        string studentCode = request.StudentCode.Trim();

        if (await db.Students.AnyAsync(
            s => s.StudentCode == studentCode))
        {
            throw new InvalidOperationException(
                "Student code already exists.");
        }

        await ValidateUniqueContactsAsync(db, request, null);

        var student = new Student
        {
            StudentCode = studentCode,
            FullName = request.FullName.Trim(),
            Gender = request.Gender.Trim(),
            DateOfBirth = request.DateOfBirth,
            Phone = NormalizeOptional(request.Phone),
            Email = NormalizeOptional(request.Email),
            Address = NormalizeOptional(request.Address),
            Status = "Active",
            PhotoPath = request.PhotoPath,
            CreatedAt = DateTime.UtcNow
        };

        db.Students.Add(student);

        await SaveStudentChangesAsync(db);

        return student.StudentId;
    }

    public async Task UpdateAsync(
        int studentId,
        SaveStudentRequest request)
    {
        await _permissionGuard.RequireAnyAsync("students.edit");
        ValidateRequest(request);

        await using var db = await _permissionGuard.CreateScopedAsync();

        var student = await db.Students.FindAsync(studentId);

        if (student is null)
            throw new KeyNotFoundException(
                "Student not found.");

        string studentCode = request.StudentCode.Trim();

        bool duplicate = await db.Students.AnyAsync(s =>
            s.StudentCode == studentCode &&
            s.StudentId != studentId);

        if (duplicate)
            throw new InvalidOperationException(
                "Student code already exists.");

        await ValidateUniqueContactsAsync(db, request, studentId);

        student.StudentCode = studentCode;
        student.FullName = request.FullName.Trim();
        student.Gender = request.Gender.Trim();
        student.DateOfBirth = request.DateOfBirth;
        student.Phone = NormalizeOptional(request.Phone);
        student.Email = NormalizeOptional(request.Email);
        student.Address = NormalizeOptional(request.Address);
        student.PhotoPath = request.PhotoPath; 
        student.UpdatedAt = DateTime.UtcNow;

        await SaveStudentChangesAsync(db);
    }

    public async Task DeactivateAsync(int studentId)
    {
        await _permissionGuard.RequireAnyAsync("students.deactivate");
        await using var db = await _permissionGuard.CreateScopedAsync();

        var student = await db.Students.FindAsync(studentId);

        if (student is null)
            throw new KeyNotFoundException(
                "Student not found.");

        student.Status = "Inactive";
        student.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
    }

    private static void ValidateRequest(
        SaveStudentRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.StudentCode) ||
            request.StudentCode.Trim().Length > 50)
            throw new ArgumentException(
                "Student code is required and must not exceed 50 characters.");

        if (string.IsNullOrWhiteSpace(request.FullName) ||
            request.FullName.Trim().Length > 150)
            throw new ArgumentException(
                "Full name is required and must not exceed 150 characters.");

        if (string.IsNullOrWhiteSpace(request.Gender) ||
            request.Gender.Trim().Length > 20)
            throw new ArgumentException("Invalid gender.");

        if (request.DateOfBirth > DateOnly.FromDateTime(DateTime.Today))
            throw new ArgumentException(
                "Date of birth cannot be in the future.");

        if (request.Phone?.Trim().Length > 30)
            throw new ArgumentException("Phone number is too long.");

        if (!string.IsNullOrEmpty(request.Phone) &&
            request.Phone.Any(c => c < '0' || c > '9'))
            throw new ArgumentException("Phone number must contain digits only (0-9).");

        if (request.Email?.Trim().Length > 150)
            throw new ArgumentException("Email is too long.");

        var email = NormalizeOptional(request.Email);
        if (email is not null &&
            (!MailAddress.TryCreate(email, out var parsed) ||
             !string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Invalid email address.");

        if (request.Address?.Trim().Length > 255)
            throw new ArgumentException("Address is too long.");

        if (request.PhotoPath?.Length > 500)
        {
            throw new ArgumentException(
                "Photo path cannot exceed 500 characters.");
        }
    }

    private static async Task ValidateUniqueContactsAsync(
        SchoolDbContext db, SaveStudentRequest request, int? studentId)
    {
        var students = db.Students.AsQueryable();
        if (studentId.HasValue)
            students = students.Where(s => s.StudentId != studentId.Value);

        var phone = NormalizeOptional(request.Phone);
        var email = NormalizeOptional(request.Email);

        if (phone is not null && await students.AnyAsync(s => s.Phone == phone))
            throw new InvalidOperationException("Phone number already exists.");

        if (email is not null && await students.AnyAsync(s => s.Email != null &&
            EF.Functions.Collate(s.Email, "Latin1_General_100_CI_AS") == email))
            throw new InvalidOperationException("Email address already exists.");
    }

    private static async Task SaveStudentChangesAsync(SchoolDbContext db)
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql &&
            (sql.Number == 2601 || sql.Number == 2627))
        {
            if (sql.Message.Contains("UX_Students_Phone"))
                throw new InvalidOperationException("Phone number already exists.", ex);
            if (sql.Message.Contains("UX_Students_Email"))
                throw new InvalidOperationException("Email address already exists.", ex);
            throw;
        }
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}
