using SchoolManagement.Application.Interfaces;

namespace SchoolManagement.Desktop.Security;

/// <summary>Current logged-in user for this single-user WinForms process.</summary>
public sealed class CurrentSchoolUser : ICurrentSchoolUser
{
    public bool IsTeacherOnly { get; private set; }
    public bool IsAdministrator { get; private set; }
    public int UserId { get; private set; }

    private readonly HashSet<string> _permissions = new(StringComparer.OrdinalIgnoreCase);
    public bool HasAny(params string[] keys) => UserId > 0 && keys.Any(_permissions.Contains);

    public void SignIn(int userId, IEnumerable<string> permissions, bool isAdministrator = false, bool isTeacherOnly = false)
    {
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
        _permissions.Clear();
        foreach (var permission in permissions) _permissions.Add(permission);
        UserId = userId;
        IsAdministrator = isAdministrator;
        IsTeacherOnly = isTeacherOnly;
    }

    public void SignOut()
    {
        UserId = 0;
        IsAdministrator = false;
        IsTeacherOnly = false;
        _permissions.Clear();
    }
}
