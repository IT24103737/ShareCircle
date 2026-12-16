using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using ShareCircle.Application.DTOs.Auth;
using ShareCircle.Application.DTOs.Verification;
using ShareCircle.Domain.Enums;
using ShareCircle.IntegrationTests.Fixtures;
using Xunit;

namespace ShareCircle.IntegrationTests.Controllers;

[Collection("Database Integration")]
public class AuthApiTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _database;

    public AuthApiTests(DatabaseFixture database)
    {
        _database = database;
    }

    private static RegisterRequest CreateRequest()
    {
        return new RegisterRequest
        {
            FirstName = "API",
            LastName = "Test",
            Email = $"{Guid.NewGuid():N}@example.com",

            PhoneNumber =
                $"+1202555{Random.Shared.Next(1000, 10000)}",

            Password = "TestPassword@123",
            ConfirmPassword = "TestPassword@123"
        };
    }

    private static HttpClient CreateClient(
        ShareCircleApiFactory factory)
    {
        return factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
    }

    private async Task DeleteUserAsync(string email)
    {
        await using var context = _database.CreateContext();

        await context.Users
            .Where(user => user.Email == email)
            .ExecuteDeleteAsync();
    }

    private static async Task<RegisterResponse> RegisterAsync(
        HttpClient client,
        RegisterRequest request)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var result =
            await response.Content
                .ReadFromJsonAsync<RegisterResponse>();

        Assert.NotNull(result);
        Assert.True(result.Succeeded);
        Assert.False(
            string.IsNullOrWhiteSpace(result.OnboardingToken));

        return result;
    }

    private static void SetToken(
        HttpClient client,
        string token)
    {
        client.DefaultRequestHeaders.Remove(
            "X-Onboarding-Token");

        client.DefaultRequestHeaders.Add(
            "X-Onboarding-Token", token);
    }

    private static string ExtractOtp(string? message)
    {
        Assert.False(string.IsNullOrWhiteSpace(message));

        // Remove HTML tags and CSS attributes.
        var plainText = Regex.Replace(
            message!,
            @"<[^>]+>",
            " ");

        plainText = WebUtility.HtmlDecode(plainText);

        // Extract only the actual six-digit OTP.
        var match = Regex.Match(
            plainText,
            @"(?<![0-9])[0-9]{6}(?![0-9])");

        Assert.True(
            match.Success,
            "Verification code was not found in the message.");

        return match.Value;
    }

    private static async Task<VerificationResponse>
        SendOtpAsync(
            HttpClient client,
            string type)
    {
        var response = await client.PostAsync(
            $"/api/auth/verification/{type}/send",
            null);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result =
            await response.Content
                .ReadFromJsonAsync<VerificationResponse>();

        Assert.NotNull(result);
        Assert.True(result.Succeeded);
        Assert.NotNull(result.ChallengeId);

        return result;
    }

    [Fact]
    public async Task Register_ValidRequest_ReturnsOnboardingToken()
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        var request = CreateRequest();

        try
        {
            var result = await RegisterAsync(client, request);

            Assert.True(result.EmailVerificationRequired);
            Assert.True(result.PhoneVerificationRequired);
            Assert.NotNull(result.UserId);
            Assert.NotNull(result.OnboardingExpiresAt);
        }
        finally
        {
            await DeleteUserAsync(request.Email);
        }
    }

    [Fact]
    public async Task Register_DuplicateEmail_IsRejected()
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        var request = CreateRequest();

        try
        {
            await RegisterAsync(client, request);

            var response = await client.PostAsJsonAsync(
                "/api/auth/register", request);

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }
        finally
        {
            await DeleteUserAsync(request.Email);
        }
    }

    [Fact]
    public async Task Register_DuplicatePhone_IsRejected()
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        var first = CreateRequest();
        var second = CreateRequest();

        second.PhoneNumber = first.PhoneNumber;

        try
        {
            await RegisterAsync(client, first);

            var response = await client.PostAsJsonAsync(
                "/api/auth/register", second);

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }
        finally
        {
            await DeleteUserAsync(first.Email);
            await DeleteUserAsync(second.Email);
        }
    }

    [Fact]
    public async Task Register_MissingPhone_IsRejected()
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        var request = CreateRequest();
        request.PhoneNumber = "";

        var response = await client.PostAsJsonAsync(
            "/api/auth/register", request);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Resume_ValidCredentials_ReturnsNewToken()
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        var request = CreateRequest();

        try
        {
            var original =
                await RegisterAsync(client, request);

            var response = await client.PostAsJsonAsync(
                "/api/auth/onboarding/resume",
                new LoginRequest
                {
                    Email = request.Email,
                    Password = request.Password
                });

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);

            var result =
                await response.Content
                    .ReadFromJsonAsync<RegisterResponse>();

            Assert.NotNull(result);
            Assert.False(string.IsNullOrWhiteSpace(
                result.OnboardingToken));

            Assert.NotEqual(
                original.OnboardingToken,
                result.OnboardingToken);

            SetToken(client, original.OnboardingToken!);

            var oldTokenResponse = await client.PostAsync(
                "/api/auth/verification/email/send",
                null);

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                oldTokenResponse.StatusCode);
        }
        finally
        {
            await DeleteUserAsync(request.Email);
        }
    }

    [Fact]
    public async Task Resume_IncorrectPassword_IsRejected()
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        var request = CreateRequest();

        try
        {
            await RegisterAsync(client, request);

            var response = await client.PostAsJsonAsync(
                "/api/auth/onboarding/resume",
                new LoginRequest
                {
                    Email = request.Email,
                    Password = "IncorrectPassword@123"
                });

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }
        finally
        {
            await DeleteUserAsync(request.Email);
        }
    }

    [Theory]
    [InlineData("email")]
    [InlineData("phone")]
    public async Task SendOtp_MissingToken_IsRejected(
        string type)
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        var response = await client.PostAsync(
            $"/api/auth/verification/{type}/send",
            null);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task SendOtp_InvalidToken_IsRejected()
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        SetToken(client, "invalid-token");

        var response = await client.PostAsync(
            "/api/auth/verification/email/send",
            null);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task SendPhone_BeforeEmailVerification_IsRejected()
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        var request = CreateRequest();

        try
        {
            var registration =
                await RegisterAsync(client, request);

            SetToken(client, registration.OnboardingToken!);

            var response = await client.PostAsync(
                "/api/auth/verification/phone/send",
                null);

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }
        finally
        {
            await DeleteUserAsync(request.Email);
        }
    }

    [Fact]
    public async Task VerifyEmail_IncorrectOtp_IsRejected()
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        var request = CreateRequest();

        try
        {
            var registration =
                await RegisterAsync(client, request);

            SetToken(client, registration.OnboardingToken!);

            var challenge =
                await SendOtpAsync(client, "email");

            var actualCode = ExtractOtp(
                factory.EmailService.GetMessage(request.Email));

            var incorrectCode =
                actualCode == "000000" ? "111111" : "000000";

            var response = await client.PostAsJsonAsync(
                "/api/auth/verification/email/verify",
                new VerifyOtpRequest
                {
                    ChallengeId = challenge.ChallengeId!.Value,
                    Code = incorrectCode
                });

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }
        finally
        {
            await DeleteUserAsync(request.Email);
        }
    }

    [Fact]
    public async Task VerifyEmail_ExpiredOtp_IsRejected()
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        var request = CreateRequest();

        try
        {
            var registration =
                await RegisterAsync(client, request);

            SetToken(client, registration.OnboardingToken!);

            var result =
                await SendOtpAsync(client, "email");

            var code = ExtractOtp(
                factory.EmailService.GetMessage(request.Email));

            await using (var context = _database.CreateContext())
            {
                var challenge =
                    await context.VerificationChallenges
                        .SingleAsync(item =>
                            item.Id == result.ChallengeId);

                challenge.ExpiresAt =
                    DateTime.UtcNow.AddSeconds(-1);

                challenge.ConcurrencyToken = Guid.NewGuid();

                await context.SaveChangesAsync();
            }

            var response = await client.PostAsJsonAsync(
                "/api/auth/verification/email/verify",
                new VerifyOtpRequest
                {
                    ChallengeId = result.ChallengeId!.Value,
                    Code = code
                });

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }
        finally
        {
            await DeleteUserAsync(request.Email);
        }
    }

    [Fact]
    public async Task FullVerificationFlow_CompletesAndRevokesSession()
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        var request = CreateRequest();

        try
        {
            var registration =
                await RegisterAsync(client, request);

            SetToken(client, registration.OnboardingToken!);

            // Email verification
            var emailChallenge =
                await SendOtpAsync(client, "email");

            var emailOtp = ExtractOtp(
                factory.EmailService.GetMessage(request.Email));

            var emailRequest = new VerifyOtpRequest
            {
                ChallengeId = emailChallenge.ChallengeId!.Value,
                Code = emailOtp
            };

            var emailResponse = await client.PostAsJsonAsync(
                "/api/auth/verification/email/verify",
                emailRequest);

            Assert.Equal(
                HttpStatusCode.OK,
                emailResponse.StatusCode);

            var emailResult = await emailResponse.Content
                .ReadFromJsonAsync<VerificationResponse>();

            Assert.NotNull(emailResult);
            Assert.True(emailResult.Succeeded);
            Assert.False(emailResult.AccountVerified);

            // Reject reused email OTP
            var reusedEmail = await client.PostAsJsonAsync(
                "/api/auth/verification/email/verify",
                emailRequest);

            Assert.Equal(
                HttpStatusCode.BadRequest,
                reusedEmail.StatusCode);

            // Phone verification
            var phoneChallenge =
                await SendOtpAsync(client, "phone");

            var phoneOtp = ExtractOtp(
                factory.SmsService.GetMessage(
                    request.PhoneNumber));

            var phoneResponse = await client.PostAsJsonAsync(
                "/api/auth/verification/phone/verify",
                new VerifyOtpRequest
                {
                    ChallengeId = phoneChallenge.ChallengeId!.Value,
                    Code = phoneOtp
                });

            Assert.Equal(
                HttpStatusCode.OK,
                phoneResponse.StatusCode);

            var phoneResult = await phoneResponse.Content
                .ReadFromJsonAsync<VerificationResponse>();

            Assert.NotNull(phoneResult);
            Assert.True(phoneResult.Succeeded);
            Assert.True(phoneResult.AccountVerified);

            // Verify session cannot be reused
            var reuseResponse = await client.PostAsync(
                "/api/auth/verification/phone/send",
                null);

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                reuseResponse.StatusCode);

            // Verify actual database state
            await using var context =
                _database.CreateContext();

            var user = await context.Users
                .SingleAsync(item =>
                    item.Email == request.Email);

            Assert.True(user.EmailConfirmed);
            Assert.True(user.PhoneNumberConfirmed);

            var session = await context.OnboardingSessions
                .SingleAsync(item =>
                    item.UserId == user.Id);

            Assert.NotNull(session.RevokedAt);

            var consumedChallenges =
                await context.VerificationChallenges
                    .CountAsync(item =>
                        item.UserId == user.Id &&
                        item.ConsumedAt != null);

            Assert.Equal(2, consumedChallenges);
        }
        finally
        {
            await DeleteUserAsync(request.Email);
        }
    }

    [Fact]
    public async Task SendEmail_ImmediateResend_IsRateLimited()
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        var request = CreateRequest();

        try
        {
            var registration =
                await RegisterAsync(client, request);

            SetToken(client, registration.OnboardingToken!);

            await SendOtpAsync(client, "email");

            var response = await client.PostAsync(
                "/api/auth/verification/email/send",
                null);

            Assert.Equal(
                HttpStatusCode.TooManyRequests,
                response.StatusCode);

            Assert.True(
                response.Headers.Contains("Retry-After"));
        }
        finally
        {
            await DeleteUserAsync(request.Email);
        }
    }

    [Fact]
    public async Task AuthEndpoint_ExceedRequestLimit_Returns429()
    {
        using var factory =
            new ShareCircleApiFactory(_database);

        using var client = CreateClient(factory);

        for (var i = 0; i < 30; i++)
        {
            var response = await client.PostAsync(
                "/api/auth/verification/email/send",
                null);

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        var limitedResponse = await client.PostAsync(
            "/api/auth/verification/email/send",
            null);

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            limitedResponse.StatusCode);
    }
}
