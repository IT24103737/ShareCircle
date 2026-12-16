using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ShareCircle.Application.Interfaces;
using ShareCircle.Application.Settings;
using ShareCircle.Domain.Entities;

namespace ShareCircle.Infrastructure.Services;

public class OtpService : IOtpService
{
    private readonly byte[] _secretKey;
    private readonly int _length;

    public OtpService(IOptions<OtpSettings> options)
    {
        var settings = options.Value;

        _length = settings.Length;

        if (_length != 6)
        {
            throw new InvalidOperationException(
                "OTP length must be six digits.");
        }

        if (string.IsNullOrWhiteSpace(settings.SecretKey))
        {
            throw new InvalidOperationException(
                "OTP secret key is not configured.");
        }

        _secretKey = Convert.FromBase64String(
            settings.SecretKey);

        if (_secretKey.Length < 32)
        {
            throw new InvalidOperationException(
                "OTP secret key must contain at least 32 bytes.");
        }
    }

    // Generate a cryptographically secure six-digit OTP
    public string GenerateCode()
    {
        var code = RandomNumberGenerator.GetInt32(
            0, 1_000_000);

        return code.ToString(
            "D6", CultureInfo.InvariantCulture);
    }

    // Bind the OTP to its specific verification challenge
    public string HashCode(
        VerificationChallenge challenge,
        string code)
    {
        var data = JsonSerializer.SerializeToUtf8Bytes(new
        {
            challenge.Id,
            challenge.UserId,
            challenge.Purpose,
            challenge.Destination,
            code
        });

        var hash = HMACSHA256.HashData(
            _secretKey, data);

        return Convert.ToHexString(hash);
    }

    // Compare the submitted OTP with the stored hash
    public bool VerifyCode(
        VerificationChallenge challenge,
        string code)
    {
        if (string.IsNullOrEmpty(code) ||
            code.Length != _length ||
            code.Any(character =>
                character < '0' || character > '9'))
        {
            return false;
        }

        if (challenge.CodeHash.Length != 64)
        {
            return false;
        }

        try
        {
            var submittedHash = Convert.FromHexString(
                HashCode(challenge, code));

            var storedHash = Convert.FromHexString(
                challenge.CodeHash);

            return CryptographicOperations.FixedTimeEquals(
                submittedHash, storedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}