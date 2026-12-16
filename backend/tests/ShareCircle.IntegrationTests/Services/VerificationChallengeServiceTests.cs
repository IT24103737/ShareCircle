using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShareCircle.Application.Settings;
using ShareCircle.Domain.Enums;
using ShareCircle.Infrastructure.Identity;
using ShareCircle.Infrastructure.Persistence;
using ShareCircle.Infrastructure.Services;
using ShareCircle.IntegrationTests.Fixtures;
using Xunit;

namespace ShareCircle.IntegrationTests.Services;

public class VerificationChallengeServiceTests
    : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _fixture;

    private static readonly OtpSettings Settings = new()
    {
        Length = 6,
        ExpirationMinutes = 5,
        MaxAttempts = 5,
        ResendCooldownSeconds = 60,

        // Test-only secret key
        SecretKey = Convert.ToBase64String(new byte[32])
    };

    public VerificationChallengeServiceTests(
        DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    private static VerificationChallengeService CreateService(
        ApplicationDbContext context)
    {
        var options = Options.Create(Settings);

        var otpService = new OtpService(options);

        return new VerificationChallengeService(
            context,
            otpService,
            options);
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        ApplicationDbContext context,
        bool emailConfirmed = false)
    {
        var id = Guid.NewGuid();

        var email = $"{id:N}@example.com";

        var user = new ApplicationUser
        {
            Id = id,
            FirstName = "Integration",
            LastName = "Test",
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            EmailConfirmed = emailConfirmed,
            PhoneNumberConfirmed = false,
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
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
    public async Task CreateChallenge_StoresHashedOtp()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            var service = CreateService(context);

            var result = await service.CreateChallengeAsync(
                user.Id,
                VerificationPurpose.EmailVerification);

            Assert.True(result.Succeeded);
            Assert.NotNull(result.ChallengeId);
            Assert.NotNull(result.Code);

            context.ChangeTracker.Clear();

            var challenge =
                await context.VerificationChallenges
                    .SingleAsync(challenge =>
                        challenge.Id == result.ChallengeId);

            Assert.Equal(user.Id, challenge.UserId);
            Assert.Equal(user.Email, challenge.Destination);
            Assert.NotEqual(result.Code, challenge.CodeHash);
            Assert.Equal(64, challenge.CodeHash.Length);
            Assert.Equal(0, challenge.FailedAttempts);
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task VerifyChallenge_CorrectOtp_ConfirmsEmail()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            var service = CreateService(context);

            var created = await service.CreateChallengeAsync(
                user.Id,
                VerificationPurpose.EmailVerification);

            Assert.True(created.Succeeded);

            var result = await service.VerifyChallengeAsync(
                created.ChallengeId!.Value,
                user.Id,
                VerificationPurpose.EmailVerification,
                created.Code!);

            Assert.True(result.Succeeded);

            context.ChangeTracker.Clear();

            var updatedUser = await context.Users
                .SingleAsync(item => item.Id == user.Id);

            Assert.True(updatedUser.EmailConfirmed);
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task VerifyChallenge_IncorrectOtp_IncreasesAttempts()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            var service = CreateService(context);

            var created = await service.CreateChallengeAsync(
                user.Id,
                VerificationPurpose.EmailVerification);

            Assert.True(created.Succeeded);

            var wrongCode =
                created.Code == "000000"
                    ? "111111"
                    : "000000";

            var result = await service.VerifyChallengeAsync(
                created.ChallengeId!.Value,
                user.Id,
                VerificationPurpose.EmailVerification,
                wrongCode);

            Assert.False(result.Succeeded);

            context.ChangeTracker.Clear();

            var challenge =
                await context.VerificationChallenges
                    .SingleAsync(item =>
                        item.Id == created.ChallengeId);

            Assert.Equal(1, challenge.FailedAttempts);
            Assert.Null(challenge.ConsumedAt);
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task VerifyChallenge_ExpiredOtp_IsRejected()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            var service = CreateService(context);

            var created = await service.CreateChallengeAsync(
                user.Id,
                VerificationPurpose.EmailVerification);

            Assert.True(created.Succeeded);

            var challenge =
                await context.VerificationChallenges
                    .SingleAsync(item =>
                        item.Id == created.ChallengeId);

            challenge.ExpiresAt =
                DateTime.UtcNow.AddSeconds(-1);

            challenge.ConcurrencyToken = Guid.NewGuid();

            await context.SaveChangesAsync();

            var result = await service.VerifyChallengeAsync(
                created.ChallengeId!.Value,
                user.Id,
                VerificationPurpose.EmailVerification,
                created.Code!);

            Assert.False(result.Succeeded);
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task VerifyChallenge_ConsumedOtp_CannotBeReused()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            var service = CreateService(context);

            var created = await service.CreateChallengeAsync(
                user.Id,
                VerificationPurpose.EmailVerification);

            Assert.True(created.Succeeded);

            var firstResult = await service.VerifyChallengeAsync(
                created.ChallengeId!.Value,
                user.Id,
                VerificationPurpose.EmailVerification,
                created.Code!);

            Assert.True(firstResult.Succeeded);

            var secondResult = await service.VerifyChallengeAsync(
                created.ChallengeId.Value,
                user.Id,
                VerificationPurpose.EmailVerification,
                created.Code!);

            Assert.False(secondResult.Succeeded);
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task VerifyChallenge_MaximumAttempts_InvalidatesOtp()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            var service = CreateService(context);

            var created = await service.CreateChallengeAsync(
                user.Id,
                VerificationPurpose.EmailVerification);

            Assert.True(created.Succeeded);

            var wrongCode =
                created.Code == "000000"
                    ? "111111"
                    : "000000";

            for (var attempt = 0;
                 attempt < Settings.MaxAttempts;
                 attempt++)
            {
                var result = await service.VerifyChallengeAsync(
                    created.ChallengeId!.Value,
                    user.Id,
                    VerificationPurpose.EmailVerification,
                    wrongCode);

                Assert.False(result.Succeeded);
            }

            context.ChangeTracker.Clear();

            var challenge =
                await context.VerificationChallenges
                    .SingleAsync(item =>
                        item.Id == created.ChallengeId);

            Assert.Equal(5, challenge.FailedAttempts);
            Assert.NotNull(challenge.InvalidatedAt);

            var finalResult = await service.VerifyChallengeAsync(
                created.ChallengeId!.Value,
                user.Id,
                VerificationPurpose.EmailVerification,
                created.Code!);

            Assert.False(finalResult.Succeeded);
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task CreateChallenge_ImmediateResend_IsRejected()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            var service = CreateService(context);

            var firstResult = await service.CreateChallengeAsync(
                user.Id,
                VerificationPurpose.EmailVerification);

            Assert.True(firstResult.Succeeded);

            var secondResult = await service.CreateChallengeAsync(
                user.Id,
                VerificationPurpose.EmailVerification);

            Assert.False(secondResult.Succeeded);
            Assert.NotNull(secondResult.RetryAfterSeconds);
            Assert.True(secondResult.RetryAfterSeconds > 0);
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task CreateChallenge_PhoneBeforeEmail_IsRejected()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(context);

        try
        {
            user.PhoneNumber = "+12025550123";

            await context.SaveChangesAsync();

            var service = CreateService(context);

            var result = await service.CreateChallengeAsync(
                user.Id,
                VerificationPurpose.PhoneVerification);

            Assert.False(result.Succeeded);
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }

    [Fact]
    public async Task VerifyChallenge_CorrectPhoneOtp_ConfirmsPhone()
    {
        await using var context = _fixture.CreateContext();

        var user = await CreateUserAsync(
            context,
            emailConfirmed: true);

        try
        {
            user.PhoneNumber = "+12025550124";

            await context.SaveChangesAsync();

            var service = CreateService(context);

            var created = await service.CreateChallengeAsync(
                user.Id,
                VerificationPurpose.PhoneVerification);

            Assert.True(created.Succeeded);

            var result = await service.VerifyChallengeAsync(
                created.ChallengeId!.Value,
                user.Id,
                VerificationPurpose.PhoneVerification,
                created.Code!);

            Assert.True(result.Succeeded);

            context.ChangeTracker.Clear();

            var updatedUser = await context.Users
                .SingleAsync(item => item.Id == user.Id);

            Assert.True(updatedUser.EmailConfirmed);
            Assert.True(updatedUser.PhoneNumberConfirmed);
        }
        finally
        {
            await DeleteUserAsync(context, user.Id);
        }
    }
}