namespace SchoolManagement.Application.DTOs.Administration;

public sealed class AdminUserDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Username { get; set; } = "";
    public string? Email { get; set; }
    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }
    public string Roles { get; set; } = "";
}

public sealed class AdminRoleDto
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = "";
    public bool IsActive { get; set; }
}

public sealed class AdminPermissionDto
{
    public int PermissionId { get; set; }
    public string PermissionKey { get; set; } = "";
    public string PermissionName { get; set; } = "";
    public string ModuleName { get; set; } = "";
}

public sealed record CreateAdminUserRequest(
    string FullName,
    string Username,
    string? Email,
    string Password,
    IReadOnlyCollection<int> RoleIds);

public sealed record CreateAdminRoleRequest(
    string RoleName,
    string? Description,
    IReadOnlyCollection<int> PermissionIds);
