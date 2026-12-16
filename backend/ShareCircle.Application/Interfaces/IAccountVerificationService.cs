using ShareCircle.Application.DTOs.Verification;
using ShareCircle.Domain.Enums;

namespace ShareCircle.Application.Interfaces;

public interface IAccountVerificationService
{
    Task<VerificationResponse> SendAsync(
        Guid userId,
        VerificationPurpose purpose,
        CancellationToken cancellationToken = default);

    Task<VerificationResponse> VerifyAsync(
        Guid userId,
        VerificationPurpose purpose,
        VerifyOtpRequest request,
        CancellationToken cancellationToken = default);
}
