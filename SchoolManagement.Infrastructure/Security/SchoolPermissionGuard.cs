using Microsoft.EntityFrameworkCore;
using SchoolManagement.Application.Interfaces;
using SchoolManagement.Infrastructure.Persistence;

namespace SchoolManagement.Infrastructure.Security;

// Read live grants from active users and active roles; deny by default.
public sealed class SchoolPermissionGuard(IDbContextFactory<SchoolDbContext> factory, ICurrentSchoolUser currentUser)
{
    public async Task RequireAnyAsync(params string[] keys)
    {
        int actor = currentUser.UserId;
        if (actor <= 0 || keys.Length == 0)
            throw new UnauthorizedAccessException("No authenticated user or permission.");
        await using var db = await factory.CreateDbContextAsync();
        if (await IsTeacherAsync(db, actor))
            keys = keys.Where(TeacherPermissions.Contains).ToArray();
        if (keys.Length == 0) throw new UnauthorizedAccessException("Access denied for teacher account.");
        bool allowed = await db.Users.AsNoTracking()
            .Where(u => u.UserId == actor && u.IsActive)
            .SelectMany(u => u.Roles.Where(r => r.IsActive))
            .SelectMany(r => r.Permissions)
            .AnyAsync(p => keys.Contains(p.PermissionKey));
        if (!allowed || currentUser.UserId != actor)
            throw new UnauthorizedAccessException("Access denied. Required permission: " + string.Join(" or ", keys));
    }

    public static readonly HashSet<string> TeacherPermissions = new(StringComparer.OrdinalIgnoreCase)
    { "dashboard.view", "students.view", "enrollments.view", "attendance.view", "attendance.manage", "grades.view", "grades.manage" };

    private static async Task<bool> IsTeacherAsync(SchoolDbContext db, int actor)
    {
        var roles = await db.Users.Where(u => u.UserId == actor && u.IsActive)
            .SelectMany(u => u.Roles.Where(r => r.IsActive)).Select(r => r.RoleName).ToListAsync();
        return roles.Contains("Teacher", StringComparer.OrdinalIgnoreCase) && !roles.Contains("Administrator", StringComparer.OrdinalIgnoreCase);
    }

    public async Task RequireAdministratorAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        if (!await db.Users.AnyAsync(u => u.UserId == currentUser.UserId && u.IsActive && u.Roles.Any(r => r.IsActive && r.RoleName == "Administrator")))
            throw new UnauthorizedAccessException("Administrator access required.");
    }

    public async Task<SchoolDbContext> CreateScopedAsync(CancellationToken ct = default, bool resultsRead = false)
    {
        var db = await factory.CreateDbContextAsync(ct);
        try
        {
            int actor = currentUser.UserId;
            if (actor <= 0 || !await db.Users.AnyAsync(u => u.UserId == actor && u.IsActive, ct))
                throw new UnauthorizedAccessException("No active session.");
            if (!await IsTeacherAsync(db, actor)) return db;
            var teacher = await db.Teachers.Where(t => t.UserId == actor && t.Status == "Active").Select(t => (int?)t.TeacherId).SingleOrDefaultAsync(ct);
            if (teacher.HasValue)
            {
                db.ScopedTeacherId = teacher.Value;
                var classes = await db.Classes.Where(c => c.IsActive && (c.HomeroomTeacherId == teacher || c.ClassSubjects.Any(s => s.TeacherId == teacher && s.AcademicYearId == c.AcademicYearId)))
                    .Select(c => new { c.ClassId, c.AcademicYearId }).ToListAsync(ct);
                db.AllowedClasses = classes.Select(c => c.ClassId).ToArray();
                db.AllowedYears = classes.Select(c => c.AcademicYearId).Distinct().ToArray();
                db.AllowedSubjects = await db.ClassSubjects.Where(s => s.TeacherId == teacher && db.AllowedClasses.Contains(s.ClassId) && s.AcademicYearId == s.Class.AcademicYearId).Select(s => s.ClassSubjectId).ToArrayAsync(ct);
                var roster = await db.Enrollments.Where(e => db.AllowedClasses.Contains(e.ClassId) && e.AcademicYearId == e.Class.AcademicYearId).Select(e => new { e.EnrollmentId, e.StudentId }).ToListAsync(ct);
                db.AllowedEnrollments = roster.Select(e => e.EnrollmentId).ToArray();
                db.AllowedStudents = roster.Select(e => e.StudentId).Distinct().ToArray();
            }
            db.ResultsRead = resultsRead;
            db.TeacherScoped = true;
            return db;
        }
        catch { await db.DisposeAsync(); throw; }
    }
}
