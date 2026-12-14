using ShareCircle.Domain.Entities;
using ShareCircle.Domain.Enums;
using Xunit;

namespace ShareCircle.UnitTests.Entities;

public class VerificationChallengeTests
{
    private static readonly DateTime CurrentTime =
        new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);

    private const int MaxAttempts = 5;

    private static VerificationChallenge CreateChallenge()
    {
        return new VerificationChallenge
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Purpose = VerificationPurpose.EmailVerification,
            Destination = "test@example.com",
            CreatedAt = CurrentTime,
            ExpiresAt = CurrentTime.AddMinutes(5),
            FailedAttempts = 0
        };
    }

    [Fact]
    public void CanVerify_ValidChallenge_ReturnsTrue()
    {
        var challenge = CreateChallenge();

        Assert.True(
            challenge.CanVerify(CurrentTime, MaxAttempts));
    }

    [Fact]
    public void IsExpired_BeforeExpiration_ReturnsFalse()
    {
        var challenge = CreateChallenge();

        Assert.False(
            challenge.IsExpired(CurrentTime.AddMinutes(4)));
    }

    [Fact]
    public void IsExpired_AtExpiration_ReturnsTrue()
    {
        var challenge = CreateChallenge();

        Assert.True(
            challenge.IsExpired(CurrentTime.AddMinutes(5)));
    }

    [Fact]
    public void CanVerify_ExpiredChallenge_ReturnsFalse()
    {
        var challenge = CreateChallenge();

        Assert.False(
            challenge.CanVerify(
                CurrentTime.AddMinutes(6),
                MaxAttempts));
    }

    [Fact]
    public void CanVerify_ConsumedChallenge_ReturnsFalse()
    {
        var challenge = CreateChallenge();

        challenge.ConsumedAt = CurrentTime;

        Assert.False(
            challenge.CanVerify(CurrentTime, MaxAttempts));
    }

    [Fact]
    public void CanVerify_InvalidatedChallenge_ReturnsFalse()
    {
        var challenge = CreateChallenge();

        challenge.InvalidatedAt = CurrentTime;

        Assert.False(
            challenge.CanVerify(CurrentTime, MaxAttempts));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(6, true)]
    public void HasReachedAttemptLimit_ReturnsExpectedResult(
        int failedAttempts,
        bool expected)
    {
        var challenge = CreateChallenge();

        challenge.FailedAttempts = failedAttempts;

        Assert.Equal(
            expected,
            challenge.HasReachedAttemptLimit(MaxAttempts));
    }

    [Fact]
    public void CanVerify_MaximumAttemptsReached_ReturnsFalse()
    {
        var challenge = CreateChallenge();

        challenge.FailedAttempts = MaxAttempts;

        Assert.False(
            challenge.CanVerify(CurrentTime, MaxAttempts));
    }

    [Fact]
    public void CanVerify_BelowMaximumAttempts_ReturnsTrue()
    {
        var challenge = CreateChallenge();

        challenge.FailedAttempts = MaxAttempts - 1;

        Assert.True(
            challenge.CanVerify(CurrentTime, MaxAttempts));
    }

    [Fact]
    public void IsConsumed_NewChallenge_ReturnsFalse()
    {
        var challenge = CreateChallenge();

        Assert.False(challenge.IsConsumed());
    }

    [Fact]
    public void IsInvalidated_NewChallenge_ReturnsFalse()
    {
        var challenge = CreateChallenge();

        Assert.False(challenge.IsInvalidated());
    }
}