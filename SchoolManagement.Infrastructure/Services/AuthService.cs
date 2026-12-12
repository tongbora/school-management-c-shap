using System;
using System.Collections.Generic;
using System.Text;


using Microsoft.EntityFrameworkCore;
using SchoolManagement.Application.Authentication.DTOs;
using SchoolManagement.Application.Authentication.Interfaces;
using SchoolManagement.Infrastructure.Persistence;
using SchoolManagement.Infrastructure.Persistence.Entities;
using SchoolManagement.Infrastructure.Security;

namespace SchoolManagement.Infrastructure.Services;

public sealed class AuthService : IAuthService
{
    private readonly IDbContextFactory<SchoolDbContext> _dbFactory;
    private readonly PasswordService _passwordService;

    public AuthService(
        IDbContextFactory<SchoolDbContext> dbFactory,
        PasswordService passwordService)
    {
        _dbFactory = dbFactory;
        _passwordService = passwordService;
    }

    public async Task<LoginResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var failure = new LoginResult(
            false,
            "Invalid username or password.",
            null,
            null,
            Array.Empty<string>(),
            Array.Empty<string>());

        if (request is null ||
            string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return failure;
        }

        await using var db = await _dbFactory
            .CreateDbContextAsync(cancellationToken);

        var username = request.Username.Trim();

        var user = await db.Users
            .Include(u => u.Roles)
            .AsSplitQuery()
            .SingleOrDefaultAsync(
                u => u.Username == username,
                cancellationToken);

        if (user is null)
            return failure;

        if (!_passwordService.VerifyPassword(
                user, request.Password))
            return failure;

        if (!user.IsActive)
            return failure;

        if (user.MustChangePassword)
        {
            return new LoginResult(
                false,
                "Password change is required. Contact an administrator.",
                null,
                null,
                Array.Empty<string>(),
                Array.Empty<string>());
        }

        var activeRoles = user.Roles
            .Where(r => r.IsActive)
            .ToList();

        if (activeRoles.Count == 0)
            return failure;

        var roleIds = activeRoles
            .Select(r => r.RoleId)
            .ToArray();

        var permissionKeys = await db.Roles
            .Where(r => roleIds.Contains(r.RoleId))
            .SelectMany(r => r.Permissions)
            .Select(p => p.PermissionKey)
            .Distinct()
            .ToListAsync(cancellationToken);

        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return new LoginResult(
            true,
            null,
            user.UserId,
            user.FullName,
            activeRoles.Select(r => r.RoleName).ToArray(),
            permissionKeys
        );
    }

    public async Task<string> RegisterAsync(string fullName, string username, string email, string password, CancellationToken cancellationToken = default)
    {
        fullName = fullName.Trim(); username = username.Trim(); email = email.Trim();
        if (fullName.Length is < 1 or > 150 || username.Length is < 1 or > 100)
            throw new ArgumentException("Enter a valid name and username.");
        if (email.Length > 150 || !System.Net.Mail.MailAddress.TryCreate(email, out var address) || address.Address != email)
            throw new ArgumentException("Enter a valid email address.");
        ValidateNewPassword(password);
        var code = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
        var digest = RecoveryDigest(code);
        var hash = _passwordService.HashPassword(new User { FullName = fullName, Username = username }, password);
        await using var root = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var strategy = root.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
            if (await db.Users.AnyAsync(u => u.Username == username || u.Email == email, cancellationToken))
                throw new ArgumentException("Username or email is unavailable.");
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.Users(FullName,Username,Email,PasswordHash,IsActive,MustChangePassword) VALUES({fullName},{username},{email},{hash},0,0)", cancellationToken);
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT dbo.UserRecoveryCodes(UserId,CodeHash) SELECT UserId,{digest} FROM dbo.Users WHERE Username={username}", cancellationToken);
            await tx.CommitAsync(cancellationToken);
        });
        return code;
    }

    public async Task<bool> ResetWithRecoveryCodeAsync(string username, string recoveryCode, string newPassword, CancellationToken cancellationToken = default)
    {
        ValidateNewPassword(newPassword);
        username = username.Trim();
        recoveryCode = recoveryCode.Trim().ToUpperInvariant();
        if (username.Length is < 1 or > 100 || recoveryCode.Length != 48 || !recoveryCode.All(Uri.IsHexDigit)) return false;
        var digest = RecoveryDigest(recoveryCode);
        var hash = _passwordService.HashPassword(new User { Username = username }, newPassword);
        await using var root = await _dbFactory.CreateDbContextAsync(cancellationToken);
        return await root.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
            var consumed = await db.Database.ExecuteSqlInterpolatedAsync($"DELETE c FROM dbo.UserRecoveryCodes c JOIN dbo.Users u ON u.UserId=c.UserId WHERE u.Username={username} AND c.CodeHash={digest} AND u.IsActive=1", cancellationToken);
            if (consumed != 1) return false;
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.Users SET PasswordHash={hash},MustChangePassword=0,UpdatedAt=SYSUTCDATETIME() WHERE Username={username}", cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return true;
        });
    }

    private static string RecoveryDigest(string code) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(code)));
    private static void ValidateNewPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 12 or > 128)
            throw new ArgumentException("Use a password of 12 to 128 characters.");
    }
}
