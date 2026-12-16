using ShareCircle.Domain.Entities;
using Xunit;

namespace ShareCircle.UnitTests.Entities;

public class OnboardingSessionTests
{
    private static readonly DateTime Now =
        new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);

    private static OnboardingSession CreateSession()
    {
        return new OnboardingSession
        {
            CreatedAt = Now,
            ExpiresAt = Now.AddMinutes(30)
        };
    }

    [Fact]
    public void IsActive_ValidSession_ReturnsTrue()
    {
        var session = CreateSession();

        Assert.True(session.IsActive(Now));
    }

    [Fact]
    public void IsActive_ExpiredSession_ReturnsFalse()
    {
        var session = CreateSession();

        Assert.False(session.IsActive(Now.AddMinutes(31)));
    }

    [Fact]
    public void IsActive_AtExpiration_ReturnsFalse()
    {
        var session = CreateSession();

        Assert.False(session.IsActive(Now.AddMinutes(30)));
    }

    [Fact]
    public void IsActive_RevokedSession_ReturnsFalse()
    {
        var session = CreateSession();

        session.RevokedAt = Now;

        Assert.False(session.IsActive(Now));
    }
}
