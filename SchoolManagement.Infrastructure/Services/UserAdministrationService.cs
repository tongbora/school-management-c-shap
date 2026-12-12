using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SchoolManagement.Infrastructure.Security;
using SchoolManagement.Infrastructure.Persistence.Entities;
using SchoolManagement.Application.DTOs.Administration;
using SchoolManagement.Application.Interfaces;
using SchoolManagement.Infrastructure.Persistence;

namespace SchoolManagement.Infrastructure.Services;

/// <summary>
/// Uses the EXISTING EF Core SchoolDbContext, not a second connection string or context.
/// EF Core SQL projection / commands avoid guessing DB-first scaffolded entity class names.
/// SQL identifiers correspond to database/01_create_database.sql.
/// </summary>
public sealed class UserAdministrationService(
    IDbContextFactory<SchoolDbContext> dbFactory,
    ICurrentSchoolUser currentUser) : IUserAdministrationService
{
    private readonly PasswordService _passwordService = new();

    private int ActorId => currentUser.UserId > 0
        ? currentUser.UserId
        : throw new UnauthorizedAccessException("No authenticated user session.");

    private static async Task<bool> HasPermissionAsync(
        SchoolDbContext db, int actorId, string key, CancellationToken ct)
        => await db.Database.SqlQuery<int>($"""
            SELECT CAST(CASE WHEN EXISTS (
              SELECT 1 FROM dbo.Users u
              JOIN dbo.UserRoles ur ON ur.UserId = u.UserId
              JOIN dbo.Roles r ON r.RoleId = ur.RoleId AND r.IsActive = 1
              JOIN dbo.RolePermissions rp ON rp.RoleId = r.RoleId
              JOIN dbo.Permissions p ON p.PermissionId = rp.PermissionId
              WHERE u.UserId = {actorId} AND u.IsActive = 1 AND p.PermissionKey = {key}
            ) THEN 1 ELSE 0 END AS INT) AS Value
            """).SingleAsync(ct) == 1;

    private async Task RequireAsync(SchoolDbContext db, string key, CancellationToken ct)
    {
        if (await db.Users.AnyAsync(u=>u.UserId==ActorId && u.Roles.Any(r=>r.IsActive && r.RoleName=="Teacher") && !u.Roles.Any(r=>r.IsActive && r.RoleName=="Administrator"), ct))
            throw new UnauthorizedAccessException("Teacher accounts cannot manage users or roles.");
        if (!await HasPermissionAsync(db, ActorId, key, ct))
            throw new UnauthorizedAccessException($"Missing permission: {key}.");
    }

    private static Task<int> CountActiveAdministratorsAsync(SchoolDbContext db, CancellationToken ct)
        => db.Database.SqlQuery<int>($"""
           SELECT CAST(COUNT(DISTINCT u.UserId) AS INT) AS Value
           FROM dbo.Users u JOIN dbo.UserRoles ur ON ur.UserId=u.UserId
           JOIN dbo.Roles r ON r.RoleId=ur.RoleId
           WHERE u.IsActive=1 AND r.RoleName=N'Administrator' AND r.IsActive=1
           """).SingleAsync(ct);

    private static async Task<bool> IsActiveAdministratorAsync(SchoolDbContext db, int userId, CancellationToken ct)
        => await db.Database.SqlQuery<int>($"""
           SELECT CAST(CASE WHEN EXISTS (
             SELECT 1 FROM dbo.Users u JOIN dbo.UserRoles ur ON ur.UserId=u.UserId
             JOIN dbo.Roles r ON r.RoleId=ur.RoleId
             WHERE u.UserId={userId} AND u.IsActive=1 AND r.IsActive=1
               AND r.RoleName=N'Administrator') THEN 1 ELSE 0 END AS INT) AS Value
           """).SingleAsync(ct) == 1;

    private static Task<bool> HasAdministratorRoleAsync(SchoolDbContext db, IEnumerable<int> roleIds, CancellationToken ct)
    {
        // This helper is only used with role IDs validated from the DB.
        var ids = roleIds.Distinct().ToList();
        return CheckAsync();
        async Task<bool> CheckAsync()
        {
            foreach (var roleId in ids)
            {
                var found = await db.Database.SqlQuery<int>($"""
                    SELECT CAST(CASE WHEN EXISTS (
                      SELECT 1 FROM dbo.Roles WHERE RoleId={roleId}
                      AND RoleName=N'Administrator' AND IsActive=1
                    ) THEN 1 ELSE 0 END AS INT) AS Value
                    """).SingleAsync(ct);
                if (found == 1) return true;
            }
            return false;
        }
    }

    private static async Task AuditAsync(SchoolDbContext db, int actor, string action,
        string entity, int entityId, string details, CancellationToken ct)
        => await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT dbo.AuditLogs(UserId,Action,EntityName,EntityId,Details)
            VALUES ({actor},{action},{entity},{entityId.ToString()},{details})
            """, ct);

    public async Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await RequireAsync(db, "users.manage", ct);
        return await db.Database.SqlQueryRaw<AdminUserDto>("""
            SELECT u.UserId,u.FullName,u.Username,u.Email,u.IsActive,u.MustChangePassword,
             COALESCE(STRING_AGG(CONVERT(NVARCHAR(MAX),r.RoleName),N', '),N'') AS Roles
            FROM dbo.Users u LEFT JOIN dbo.UserRoles ur ON ur.UserId=u.UserId
            LEFT JOIN dbo.Roles r ON r.RoleId=ur.RoleId
            GROUP BY u.UserId,u.FullName,u.Username,u.Email,u.IsActive,u.MustChangePassword
            """).OrderBy(x => x.FullName).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<AdminRoleDto>> GetRolesAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await RequireAsync(db, "users.manage", ct);
        return await db.Database.SqlQueryRaw<AdminRoleDto>(
            "SELECT RoleId,RoleName,IsActive FROM dbo.Roles ORDER BY RoleName").ToListAsync(ct);
    }

    public async Task<IReadOnlyList<AdminPermissionDto>> GetPermissionsAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await RequireAsync(db, "roles.manage", ct);
        return await db.Database.SqlQueryRaw<AdminPermissionDto>(
            "SELECT PermissionId,PermissionKey,PermissionName,ModuleName FROM dbo.Permissions ORDER BY ModuleName,PermissionName")
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<int>> GetUserRoleIdsAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await RequireAsync(db, "users.manage", ct);
        return await db.Database.SqlQuery<int>($"SELECT RoleId AS Value FROM dbo.UserRoles WHERE UserId={userId}").ToListAsync(ct);
    }

    public async Task<IReadOnlyList<int>> GetRolePermissionIdsAsync(int roleId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await RequireAsync(db, "roles.manage", ct);
        return await db.Database.SqlQuery<int>($"SELECT PermissionId AS Value FROM dbo.RolePermissions WHERE RoleId={roleId}").ToListAsync(ct);
    }

    private static async Task ValidateRolesAsync(SchoolDbContext db, IReadOnlyCollection<int> roleIds, CancellationToken ct)
    {
        if (roleIds.Count == 0) throw new ArgumentException("Select at least one role.");
        foreach (var id in roleIds.Distinct())
        {
            int valid = await db.Database.SqlQuery<int>($"""
                 SELECT CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.Roles WHERE RoleId={id} AND IsActive=1)
                 THEN 1 ELSE 0 END AS INT) AS Value
                 """).SingleAsync(ct);
            if (valid == 0) throw new ArgumentException($"Role {id} does not exist or is inactive.");
        }
    }

    private async Task RequireAdministratorAsync(SchoolDbContext db, CancellationToken ct)
    {
        if (!await IsActiveAdministratorAsync(db, ActorId, ct))
            throw new UnauthorizedAccessException("Only an active Administrator may change accounts, roles or permissions.");
    }

    public async Task<int> CreateRoleAsync(CreateAdminRoleRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var name = request.RoleName?.Trim() ?? "";
        var description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        if (name.Length == 0 || name.Length > 100) throw new ArgumentException("Role name must contain 1 to 100 characters.");
        if (description is { Length: > 500 }) throw new ArgumentException("Description is too long.");
        if (request.PermissionIds == null) throw new ArgumentException("Select permissions.");
        var ids = request.PermissionIds.Distinct().ToArray();
        await using var root = await dbFactory.CreateDbContextAsync(ct);
        var strategy = root.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await RequireAsync(db, "roles.manage", ct);
            await RequireAdministratorAsync(db, ct);
            if (await db.Database.SqlQuery<int>($"SELECT CAST(COUNT(*) AS INT) AS Value FROM dbo.Roles WHERE RoleName={name}").SingleAsync(ct) != 0)
                throw new ArgumentException("Role name already exists.");
            foreach (int id in ids)
                if (await db.Database.SqlQuery<int>($"SELECT CAST(COUNT(*) AS INT) AS Value FROM dbo.Permissions WHERE PermissionId={id}").SingleAsync(ct) != 1)
                    throw new ArgumentException($"Unknown permission: {id}");
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.Roles(RoleName,Description,IsActive) VALUES ({name},{description},1)", ct);
            int roleId = await db.Database.SqlQuery<int>($"SELECT RoleId AS Value FROM dbo.Roles WHERE RoleName={name}").SingleAsync(ct);
            foreach (int id in ids)
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.RolePermissions(RoleId,PermissionId) VALUES ({roleId},{id})", ct);
            await AuditAsync(db, ActorId, "ROLE_CREATE", "Roles", roleId, "Created role and initial permissions", ct);
            await tx.CommitAsync(ct);
            return roleId;
        });
    }

    public async Task<int> CreateUserAsync(CreateAdminUserRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 150)
            throw new ArgumentException("Full name must be between 1 and 150 characters.");
        if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Trim().Length > 100)
            throw new ArgumentException("Username must be between 1 and 100 characters.");
        if (request.Email is { Length: > 150 }) throw new ArgumentException("Email is too long.");
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 12 || request.Password.Length > 128) throw new ArgumentException("Use a password of 12 to 128 characters.");
        if (!string.IsNullOrWhiteSpace(request.Email) && !System.Net.Mail.MailAddress.TryCreate(request.Email.Trim(), out _)) throw new ArgumentException("Invalid email address.");

        var fullName = request.FullName.Trim();
        var username = request.Username.Trim();
        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        var passwordHash = _passwordService.HashPassword(new User { Username = username, FullName = fullName }, request.Password);

        await using var root = await dbFactory.CreateDbContextAsync(ct);
        var strategy = root.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await RequireAsync(db, "users.manage", ct);
            await RequireAdministratorAsync(db, ct);
            await ValidateRolesAsync(db, request.RoleIds, ct);

            int exists = await db.Database.SqlQuery<int>($"""
                SELECT CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.Users WHERE Username={username})
                THEN 1 ELSE 0 END AS INT) AS Value
                """).SingleAsync(ct);
            if (exists == 1) throw new ArgumentException("Username already exists.");

            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT dbo.Users(FullName,Username,Email,PasswordHash,IsActive,MustChangePassword)
                VALUES ({fullName},{username},{email},{passwordHash},1,0)
                """, ct);
            int newId = await db.Database.SqlQuery<int>($"""
                SELECT UserId AS Value FROM dbo.Users WHERE Username={username}
                """).SingleAsync(ct);
            foreach (var roleId in request.RoleIds.Distinct())
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.UserRoles(UserId,RoleId) VALUES({newId},{roleId})", ct);
            await AuditAsync(db, ActorId, "USER_CREATE", "Users", newId, "Created user and initial roles", ct);
            await tx.CommitAsync(ct);
            return newId;
        });
    }

    public async Task SetUserRolesAsync(int userId, IReadOnlyCollection<int> roleIds, CancellationToken ct = default)
    {
        await using var root = await dbFactory.CreateDbContextAsync(ct);
        var strategy = root.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await RequireAsync(db, "users.manage", ct);
            await RequireAdministratorAsync(db, ct);
            await ValidateRolesAsync(db, roleIds, ct);
            int targetExists = await db.Database.SqlQuery<int>($"SELECT CAST(COUNT(*) AS INT) AS Value FROM dbo.Users WHERE UserId={userId}").SingleAsync(ct);
            if (targetExists == 0) throw new ArgumentException("User does not exist.");
            bool losesAdmin = await IsActiveAdministratorAsync(db, userId, ct)
                && !await HasAdministratorRoleAsync(db, roleIds, ct);
            if (losesAdmin && await CountActiveAdministratorsAsync(db, ct) <= 1)
                throw new InvalidOperationException("Cannot remove the last active Administrator.");
            if (userId == ActorId && losesAdmin)
                throw new InvalidOperationException("You cannot remove your own Administrator role.");

            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM dbo.UserRoles WHERE UserId={userId}", ct);
            foreach (var roleId in roleIds.Distinct())
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.UserRoles(UserId,RoleId) VALUES({userId},{roleId})", ct);
            await AuditAsync(db, ActorId, "USER_ROLES_UPDATE", "Users", userId, "Updated role membership", ct);
            await tx.CommitAsync(ct);
        });
    }

    public async Task SetUserActiveAsync(int userId, bool active, CancellationToken ct = default)
    {
        await using var root = await dbFactory.CreateDbContextAsync(ct);
        var strategy = root.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await RequireAsync(db, "users.manage", ct);
            await RequireAdministratorAsync(db, ct);
            if (!active && userId == ActorId) throw new InvalidOperationException("You cannot disable your own account.");
            if (!active && await IsActiveAdministratorAsync(db, userId, ct)
                && await CountActiveAdministratorsAsync(db, ct) <= 1)
                throw new InvalidOperationException("Cannot disable the last active Administrator.");
            int changed = await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE dbo.Users SET IsActive={active},UpdatedAt=SYSUTCDATETIME() WHERE UserId={userId}
                """, ct);
            if (changed == 0) throw new ArgumentException("User does not exist.");
            await AuditAsync(db, ActorId, active ? "USER_ENABLE" : "USER_DISABLE", "Users", userId,
                active ? "Account enabled" : "Account disabled", ct);
            await tx.CommitAsync(ct);
        });
    }

    public async Task SetRolePermissionsAsync(int roleId, IReadOnlyCollection<int> permissionIds, CancellationToken ct = default)
    {
        await using var root = await dbFactory.CreateDbContextAsync(ct);
        var strategy = root.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await RequireAsync(db, "roles.manage", ct);
            await RequireAdministratorAsync(db, ct);
            int roleState = await db.Database.SqlQuery<int>($"""
                SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleId={roleId}
                  AND RoleName=N'Administrator') THEN 2
                  WHEN EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleId={roleId} AND IsActive=1) THEN 1
                  ELSE 0 END AS INT) AS Value
                """).SingleAsync(ct);
            if (roleState == 2) throw new InvalidOperationException("Administrator permissions are protected.");
            if (roleState == 0) throw new ArgumentException("Role does not exist or is inactive.");

            foreach (var permissionId in permissionIds.Distinct())
            {
                var exists = await db.Database.SqlQuery<int>($"SELECT CAST(COUNT(*) AS INT) AS Value FROM dbo.Permissions WHERE PermissionId={permissionId}").SingleAsync(ct);
                if (exists != 1) throw new ArgumentException($"Unknown permission: {permissionId}");
            }
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM dbo.RolePermissions WHERE RoleId={roleId}", ct);
            foreach (var permissionId in permissionIds.Distinct())
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.RolePermissions(RoleId,PermissionId) VALUES ({roleId},{permissionId})", ct);
            await AuditAsync(db, ActorId, "ROLE_PERMISSIONS_UPDATE", "Roles", roleId, "Updated role permissions", ct);
            await tx.CommitAsync(ct);
        });
    }
}
