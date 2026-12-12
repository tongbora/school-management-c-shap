using System;
using System.Collections.Generic;
using System.Text;

using SchoolManagement.Application.Authentication.DTOs;

namespace SchoolManagement.Application.Authentication.Interfaces;

public interface IAuthService
{
    Task<string> RegisterAsync(string fullName, string username, string email, string password, CancellationToken cancellationToken = default);
    Task<bool> ResetWithRecoveryCodeAsync(string username, string recoveryCode, string newPassword, CancellationToken cancellationToken = default);

    Task<LoginResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);
}
