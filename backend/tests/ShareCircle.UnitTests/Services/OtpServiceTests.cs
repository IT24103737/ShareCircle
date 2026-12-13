using Microsoft.Extensions.Options;
using ShareCircle.Application.Settings;
using ShareCircle.Domain.Entities;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Services;
using Xunit;

namespace ShareCircle.UnitTests.Services;

public class OtpServiceTests
{
    private static OtpService CreateService()
    {
        var settings = new OtpSettings
        {
            Length = 6,
            ExpirationMinutes = 5,
            MaxAttempts = 5,
            ResendCooldownSeconds = 60,

            // Test-only key
            SecretKey = Convert.ToBase64String(new byte[32])
        };

        return new OtpService(Options.Create(settings));
    }

    private static VerificationChallenge CreateChallenge()
    {
        return new VerificationChallenge
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Purpose = VerificationPurpose.EmailVerification,
            Destination = "test@example.com",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(5)
        };
    }

    [Fact]
    public void GenerateCode_ReturnsSixDigits()
    {
        var service = CreateService();

        var code = service.GenerateCode();

        Assert.Matches("^[0-9]{6}$", code);
    }

    [Fact]
    public void HashCode_ReturnsValidHexadecimalHash()
    {
        var service = CreateService();
        var challenge = CreateChallenge();

        var hash = service.HashCode(challenge, "123456");

        Assert.Matches("^[A-F0-9]{64}$", hash);
    }

    [Fact]
    public void VerifyCode_WithCorrectCode_ReturnsTrue()
    {
        var service = CreateService();
        var challenge = CreateChallenge();

        challenge.CodeHash =
            service.HashCode(challenge, "123456");

        var result = service.VerifyCode(challenge, "123456");

        Assert.True(result);
    }

    [Fact]
    public void VerifyCode_WithIncorrectCode_ReturnsFalse()
    {
        var service = CreateService();
        var challenge = CreateChallenge();

        challenge.CodeHash =
            service.HashCode(challenge, "123456");

        var result = service.VerifyCode(challenge, "654321");

        Assert.False(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("1234567")]
    [InlineData("ABCDEF")]
    [InlineData("12AB56")]
    public void VerifyCode_WithInvalidFormat_ReturnsFalse(
        string invalidCode)
    {
        var service = CreateService();
        var challenge = CreateChallenge();

        challenge.CodeHash =
            service.HashCode(challenge, "123456");

        var result =
            service.VerifyCode(challenge, invalidCode);

        Assert.False(result);
    }

    [Fact]
    public void VerifyCode_WithDifferentChallenge_ReturnsFalse()
    {
        var service = CreateService();

        var originalChallenge = CreateChallenge();
        var anotherChallenge = CreateChallenge();

        anotherChallenge.UserId = originalChallenge.UserId;

        anotherChallenge.CodeHash =
            service.HashCode(originalChallenge, "123456");

        var result =
            service.VerifyCode(anotherChallenge, "123456");

        Assert.False(result);
    }

    [Fact]
    public void VerifyCode_WithDifferentPurpose_ReturnsFalse()
    {
        var service = CreateService();
        var challenge = CreateChallenge();

        challenge.CodeHash =
            service.HashCode(challenge, "123456");

        challenge.Purpose =
            VerificationPurpose.PasswordReset;

        var result =
            service.VerifyCode(challenge, "123456");

        Assert.False(result);
    }

    [Fact]
    public void VerifyCode_WithDifferentDestination_ReturnsFalse()
    {
        var service = CreateService();
        var challenge = CreateChallenge();

        challenge.CodeHash =
            service.HashCode(challenge, "123456");

        challenge.Destination = "another@example.com";

        var result =
            service.VerifyCode(challenge, "123456");

        Assert.False(result);
    }

    [Fact]
    public void Constructor_WithMissingSecretKey_ThrowsException()
    {
        var settings = new OtpSettings
        {
            SecretKey = string.Empty
        };

        Assert.Throws<InvalidOperationException>(() =>
            new OtpService(Options.Create(settings)));
    }

    [Fact]
    public void Constructor_WithShortSecretKey_ThrowsException()
    {
        var settings = new OtpSettings
        {
            SecretKey =
                Convert.ToBase64String(new byte[8])
        };

        Assert.Throws<InvalidOperationException>(() =>
            new OtpService(Options.Create(settings)));
    }
}