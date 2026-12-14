using ShareCircle.Application.DTOs.Verification;
using ShareCircle.Domain.Enums;

namespace ShareCircle.Application.Interfaces;

public interface IVerificationChallengeService
{
    Task<CreateChallengeResult> CreateChallengeAsync(
        Guid userId,
        VerificationPurpose purpose,
        CancellationToken cancellationToken = default);

    Task<VerifyChallengeResult> VerifyChallengeAsync(
        Guid challengeId,
        Guid userId,
        VerificationPurpose purpose,
        string code,
        CancellationToken cancellationToken = default);
}