using SchoolManagement.Application.DTOs.Administration;

namespace SchoolManagement.Application.Interfaces;

public interface IUserAdministrationService
{
    Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AdminRoleDto>> GetRolesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AdminPermissionDto>> GetPermissionsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<int>> GetUserRoleIdsAsync(int userId, CancellationToken ct = default);
    Task<IReadOnlyList<int>> GetRolePermissionIdsAsync(int roleId, CancellationToken ct = default);
    Task<int> CreateRoleAsync(CreateAdminRoleRequest request, CancellationToken ct = default);
    Task<int> CreateUserAsync(CreateAdminUserRequest request, CancellationToken ct = default);
    Task SetUserRolesAsync(int userId, IReadOnlyCollection<int> roleIds, CancellationToken ct = default);
    Task SetUserActiveAsync(int userId, bool active, CancellationToken ct = default);
    Task SetRolePermissionsAsync(int roleId, IReadOnlyCollection<int> permissionIds, CancellationToken ct = default);
}

// Implement with the application's actual authenticated session.
// NEVER use a hardcoded ID or an editable field for the actor ID.
public interface ICurrentSchoolUser
{
    int UserId { get; }
}
