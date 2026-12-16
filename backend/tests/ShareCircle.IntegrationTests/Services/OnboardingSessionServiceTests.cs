using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShareCircle.Application.Settings;
using ShareCircle.Infrastructure.Identity;
using ShareCircle.Infrastructure.Persistence;
using ShareCircle.Infrastructure.Services;
using ShareCircle.IntegrationTests.Fixtures;
using Xunit;

namespace ShareCircle.IntegrationTests.Services;

[Collection("Database Integration")]
public class OnboardingSessionServiceTests
    : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _fixture;

    public OnboardingSessionServiceTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    private static OnboardingSessionService CreateService(
        ApplicationDbContext context)
    {
        return new OnboardingSessionService(
            context,
            Options.Create(new OnboardingSettings
            {
                ExpirationMinutes = 30
            }));
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        ApplicationDbContext context,
        bool verified = false,
        bool active = true)
    {
        var id = Guid.NewGuid();
        var email = $"{id:N}@example.com";

        var user = new ApplicationUser
        {
            Id = id,
            FirstName = "Onboarding",
            LastName = "Test",
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            EmailConfirmed = verified,
            PhoneNumberConfirmed = verified,
            IsActive = active,
            CreatedAt = DateTime.UtcNow,
            SecurityStamp = Guid.NewGuid().ToString()
        };

        context.Users.Add(user);

        await context.SaveChangesAsync();

        return user;
    }

    private static async Task DeleteUserAsync(
        ApplicationDbContext context,
        Guid userId)
    {
        context.ChangeTracker.Clear();

        await context.Users
            .Where(user => user.Id == userId)
            .ExecuteDeleteAsync();
    }

    [Fact]
    public async Task CreateAsync_StoresHashedToken()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            var service = CreateService(context);

            var result = await service.CreateAsync(user.Id, user.SecurityStamp);

            Assert.Equal(64, result.Token.Length);
            Assert.True(result.ExpiresAt > DateTime.UtcNow);

            var session = await context.OnboardingSessions
                .SingleAsync(item => item.UserId == user.Id);

            Assert.NotEqual(result.Token, session.TokenHash);
            Assert.Equal(64, session.TokenHash.Length);
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task ValidateAsync_ValidToken_ReturnsUserId()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            var service = CreateService(context);

            var session = await service.CreateAsync(user.Id, user.SecurityStamp);

            var result = await service.ValidateAsync(session.Token);

            Assert.Equal(user.Id, result);
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task ValidateAsync_InvalidToken_ReturnsNull()
    {
        await using var context = _fixture.CreateContext();

        var service = CreateService(context);

        var result = await service.ValidateAsync("invalid-token");

        Assert.Null(result);
    }

    [Fact]
    public async Task ValidateAsync_ExpiredToken_ReturnsNull()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            var service = CreateService(context);

            var result = await service.CreateAsync(user.Id, user.SecurityStamp);

            var session = await context.OnboardingSessions
                .SingleAsync(item => item.UserId == user.Id);

            session.ExpiresAt = DateTime.UtcNow.AddSeconds(-1);
            session.ConcurrencyToken = Guid.NewGuid();

            await context.SaveChangesAsync();

            var validated = await service.ValidateAsync(result.Token);

            Assert.Null(validated);
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task RevokeAsync_PreventsTokenReuse()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            var service = CreateService(context);

            var session = await service.CreateAsync(user.Id, user.SecurityStamp);

            await service.RevokeAsync(session.Token);

            var result = await service.ValidateAsync(session.Token);

            Assert.Null(result);
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task CreateAsync_NewSession_RevokesPreviousSession()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            var service = CreateService(context);

            var firstSession = await service.CreateAsync(user.Id, user.SecurityStamp);
            var secondSession = await service.CreateAsync(user.Id, user.SecurityStamp);

            Assert.NotEqual(
                firstSession.Token,
                secondSession.Token);

            Assert.Null(
                await service.ValidateAsync(firstSession.Token));

            Assert.Equal(
                user.Id,
                await service.ValidateAsync(secondSession.Token));
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task CreateAsync_VerifiedUser_ThrowsException()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(
            context, verified: true);

        try
        {
            var service = CreateService(context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateAsync(user.Id, user.SecurityStamp));
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task CreateAsync_InactiveUser_ThrowsException()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(
            context, active: false);

        try
        {
            var service = CreateService(context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateAsync(user.Id, user.SecurityStamp));
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task ValidateAsync_FullyVerifiedUser_ReturnsNull()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            var service = CreateService(context);

            var session = await service.CreateAsync(user.Id, user.SecurityStamp);

            user.EmailConfirmed = true;
            user.PhoneNumberConfirmed = true;

            await context.SaveChangesAsync();

            Assert.Null(
                await service.ValidateAsync(session.Token));
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }
}
