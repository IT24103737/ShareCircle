using ShareCircle.Application.DTOs.Auth;

namespace ShareCircle.Application.Interfaces;

public interface IPasswordRecoveryService
{
    bool TryRequestReset(string email);

    Task<PasswordResetResult> ResetAsync(
        PasswordResetRequest request,
        CancellationToken cancellationToken = default);
}
