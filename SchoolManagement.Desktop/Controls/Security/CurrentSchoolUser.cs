using SchoolManagement.Application.Interfaces;

namespace SchoolManagement.Desktop.Security;

/// <summary>Current logged-in user for this single-user WinForms process.</summary>
public sealed class CurrentSchoolUser : ICurrentSchoolUser
{
    public int UserId { get; private set; }

    public void SignIn(int userId)
    {
        if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
        UserId = userId;
    }

    public void SignOut() => UserId = 0;
}
