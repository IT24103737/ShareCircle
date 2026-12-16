using ShareCircle.Domain.Entities;

namespace ShareCircle.Application.Interfaces;

public interface IOtpService
{
    string GenerateCode();

    string HashCode(
        VerificationChallenge challenge,
        string code);

    bool VerifyCode(
        VerificationChallenge challenge,
        string code);
}