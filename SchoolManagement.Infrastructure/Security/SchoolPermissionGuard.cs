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
        bool allowed = await db.Users.AsNoTracking()
            .Where(u => u.UserId == actor && u.IsActive)
            .SelectMany(u => u.Roles.Where(r => r.IsActive))
            .SelectMany(r => r.Permissions)
            .AnyAsync(p => keys.Contains(p.PermissionKey));
        if (!allowed || currentUser.UserId != actor)
            throw new UnauthorizedAccessException("Access denied. Required permission: " + string.Join(" or ", keys));
    }
}
