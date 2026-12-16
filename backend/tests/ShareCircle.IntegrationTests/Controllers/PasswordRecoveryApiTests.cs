using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShareCircle.Application.DTOs.Auth;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Constants;
using ShareCircle.Infrastructure.Identity;
using ShareCircle.IntegrationTests.Fixtures;
using Xunit;

namespace ShareCircle.IntegrationTests.Controllers;

[Collection("Database Integration")]
public sealed class PasswordRecoveryApiTests : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private const string ForgotPath = "/api/auth/password/forgot";
    private const string ResetPath = "/api/auth/password/reset";
    private const string LoginPath = "/api/auth/login";
    private const string TestPassword = "TestPassword@123";
    private const string NewTestPassword = "NewTestPassword@456";

    private readonly DatabaseFixture _database;
    private readonly ShareCircleApiFactory _factory;
    private readonly HttpClient _client;
    private readonly List<Guid> _createdUserIds = [];

    public PasswordRecoveryApiTests(DatabaseFixture database)
    {
        _database = database;
        _factory = new ShareCircleApiFactory(database);
        _client = CreateClient(_factory);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();

        await using var context = _database.CreateContext();
        await context.Users.Where(user => _createdUserIds.Contains(user.Id)).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Forgot_ReturnsSameResponseForEveryAccount_AndThrottlesEmailPerUser()
    {
        var eligible = await CreateUserAsync();
        var unconfirmed = await CreateUserAsync(emailConfirmed: false);
        var inactive = await CreateUserAsync(active: false);
        var unknownEmail = $"{Guid.NewGuid():N}@example.com";
        var lastInQueue = await CreateUserAsync();

        foreach (var email in new[]
        {
            eligible.Email!, unconfirmed.Email!, inactive.Email!, unknownEmail,
            eligible.Email!.ToUpperInvariant(), lastInQueue.Email!
        })
        {
            await RequestResetAsync(_client, email);
        }

        // Delivery to the last recipient confirms the worker has processed the earlier requests.
        await ReadCodeAsync(lastInQueue.Email!);
        Assert.Equal(1, _factory.EmailService.GetMessageCount(eligible.Email!));
        Assert.Equal(0, _factory.EmailService.GetMessageCount(unconfirmed.Email!));
        Assert.Equal(0, _factory.EmailService.GetMessageCount(inactive.Email!));
        Assert.Equal(0, _factory.EmailService.GetMessageCount(unknownEmail));
    }

    [Fact]
    public async Task Reset_ChangesPasswordOnce_AndRevokesAllExistingSessionsAndCodes()
    {
        var user = await CreateUserAsync();
        var firstSession = await LoginAsync(user.Email!, TestPassword);
        var secondSession = await LoginAsync(user.Email!, TestPassword);

        await using var context = _database.CreateContext();
        var lockoutEnd = DateTimeOffset.UtcNow.AddMinutes(15);
        await context.Users.Where(candidate => candidate.Id == user.Id).ExecuteUpdateAsync(setters => setters
            .SetProperty(candidate => candidate.LockoutEnd, lockoutEnd)
            .SetProperty(candidate => candidate.AccessFailedCount, 4));

        string otherCode;
        using (var scope = _factory.Services.CreateScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var currentUser = await manager.FindByIdAsync(user.Id.ToString());
            Assert.NotNull(currentUser);
            var otherToken = await manager.GeneratePasswordResetTokenAsync(currentUser);
            otherCode = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(otherToken));
        }

        var code = await GetRecoveryCodeAsync(_client, user.Email!);
        using var reset = await ResetAsync(_client, user.Email!, code);
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        var savedUser = await context.Users.SingleAsync(candidate => candidate.Id == user.Id);
        Assert.Null(savedUser.LockoutEnd);
        Assert.Equal(0, savedUser.AccessFailedCount);
        foreach (var session in new[] { firstSession, secondSession })
        {
            using var access = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
            access.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
            using var profile = await _client.SendAsync(access);
            Assert.Equal(HttpStatusCode.Unauthorized, profile.StatusCode);

            using var refresh = await _client.PostAsJsonAsync("/api/auth/refresh",
                new RefreshTokenRequest { RefreshToken = session.RefreshToken! });
            Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        }

        using var replay = await ResetAsync(_client, user.Email!, code);
        await AssertInvalidCodeAsync(replay);
        using var outstanding = await ResetAsync(_client, user.Email!, otherCode);
        await AssertInvalidCodeAsync(outstanding);

        using var oldPassword = await PostLoginAsync(user.Email!, TestPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, oldPassword.StatusCode);
        await LoginAsync(user.Email!, NewTestPassword);
    }

    [Fact]
    public async Task Reset_AnExpiredEmailCodeCannotChangeThePassword()
    {
        using var expiredTokens = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.Configure<PasswordRecoveryTokenOptions>(options => options.TokenLifespan = TimeSpan.Zero)));
        using var client = CreateClient(expiredTokens);
        var user = await CreateUserAsync();
        var code = await GetRecoveryCodeAsync(client, user.Email!);

        using var reset = await ResetAsync(client, user.Email!, code);

        await AssertInvalidCodeAsync(reset);
        await LoginAsync(user.Email!, TestPassword);
    }

    [Fact]
    public async Task Reset_RejectsMalformedAndCrossAccountCodesWithoutConsumingLegitimateCode()
    {
        var account = await CreateUserAsync();
        var otherUser = await CreateUserAsync();
        var code = await GetRecoveryCodeAsync(_client, account.Email!);

        using var malformed = await ResetAsync(_client, account.Email!, "!!!");
        await AssertInvalidCodeAsync(malformed);
        using var crossAccount = await ResetAsync(_client, otherUser.Email!, code);
        await AssertInvalidCodeAsync(crossAccount);
        await LoginAsync(otherUser.Email!, TestPassword);

        using var legitimate = await ResetAsync(_client, account.Email!, code);
        Assert.Equal(HttpStatusCode.NoContent, legitimate.StatusCode);
    }

    [Fact]
    public async Task Reset_PasswordPolicyFailureDoesNotConsumeTheCode()
    {
        var user = await CreateUserAsync();
        var code = await GetRecoveryCodeAsync(_client, user.Email!);

        using var weak = await ResetAsync(_client, user.Email!, code, "weakpassword");
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        var result = await weak.Content.ReadFromJsonAsync<PasswordResetResult>();
        Assert.NotNull(result);
        Assert.False(result.Succeeded);
        Assert.NotEmpty(Assert.IsAssignableFrom<IReadOnlyList<string>>(result.Errors));

        using var valid = await ResetAsync(_client, user.Email!, code);
        Assert.Equal(HttpStatusCode.NoContent, valid.StatusCode);
    }

    [Fact]
    public async Task Reset_TwoRequestsUsingTheSameCodeSucceedOnlyOnce()
    {
        var user = await CreateUserAsync();
        var code = await GetRecoveryCodeAsync(_client, user.Email!);

        var firstRequest = ResetAsync(_client, user.Email!, code);
        var secondRequest = ResetAsync(_client, user.Email!, code);
        await Task.WhenAll(firstRequest, secondRequest);
        using var first = await firstRequest;
        using var second = await secondRequest;
        HttpResponseMessage[] responses = [first, second];

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NoContent);
        await AssertInvalidCodeAsync(Assert.Single(responses, response => response.StatusCode == HttpStatusCode.BadRequest));
    }

    [Fact]
    public async Task Reset_RevokesOnboardingAndPreventsIssuanceWithThePreviousSecurityStamp()
    {
        var user = await CreateUserAsync(phoneConfirmed: false);
        using var resume = await _client.PostAsJsonAsync("/api/auth/onboarding/resume",
            new LoginRequest { Email = user.Email!, Password = TestPassword });
        Assert.Equal(HttpStatusCode.OK, resume.StatusCode);
        var onboarding = await resume.Content.ReadFromJsonAsync<RegisterResponse>();
        Assert.NotNull(onboarding);
        Assert.True(!string.IsNullOrWhiteSpace(onboarding.OnboardingToken));

        var code = await GetRecoveryCodeAsync(_client, user.Email!);
        using var reset = await ResetAsync(_client, user.Email!, code);
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        using var send = new HttpRequestMessage(HttpMethod.Post, "/api/auth/verification/phone/send");
        send.Headers.Add("X-Onboarding-Token", onboarding.OnboardingToken);
        using var response = await _client.SendAsync(send);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var onboardingService = scope.ServiceProvider.GetRequiredService<IOnboardingSessionService>();
        await Assert.ThrowsAsync<InvalidOperationException>(() => onboardingService.CreateAsync(user.Id, user.SecurityStamp));
    }

    [Fact]
    public async Task Forgot_UsesTheAuthRateLimit()
    {
        var email = $"{Guid.NewGuid():N}@example.com";
        for (var request = 0; request < 30; request++)
        {
            await RequestResetAsync(_client, email);
        }

        using var limited = await _client.PostAsJsonAsync(ForgotPath, new PasswordRecoveryRequest { Email = email });
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory)
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    private async Task<ApplicationUser> CreateUserAsync(
        bool emailConfirmed = true,
        bool phoneConfirmed = true,
        bool active = true)
    {
        using var scope = _factory.Services.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var id = Guid.NewGuid();
        var email = $"{id:N}@example.com";
        var user = new ApplicationUser
        {
            Id = id,
            UserName = email,
            Email = email,
            FirstName = "Recovery",
            LastName = "Test",
            PhoneNumber = $"+1202{RandomNumberGenerator.GetInt32(1000000, 10000000)}",
            EmailConfirmed = emailConfirmed,
            PhoneNumberConfirmed = phoneConfirmed,
            IsActive = active
        };

        _createdUserIds.Add(user.Id);
        Assert.True((await manager.CreateAsync(user, TestPassword)).Succeeded);
        Assert.True((await manager.AddToRoleAsync(user, Roles.User)).Succeeded);
        return user;
    }

    private Task<HttpResponseMessage> PostLoginAsync(string email, string password)
    {
        return _client.PostAsJsonAsync(LoginPath, new LoginRequest { Email = email, Password = password });
    }

    private async Task<LoginResponse> LoginAsync(string email, string password)
    {
        using var response = await PostLoginAsync(email, password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(result);
        return result;
    }

    private async Task<string> GetRecoveryCodeAsync(HttpClient client, string email)
    {
        await RequestResetAsync(client, email);
        return await ReadCodeAsync(email);
    }

    private static async Task RequestResetAsync(HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync(ForgotPath, new PasswordRecoveryRequest { Email = email });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("If the account can be recovered, a password reset code will be sent.",
            result.GetProperty("message").GetString());
        Assert.False(result.TryGetProperty("token", out _));
    }

    private async Task<string> ReadCodeAsync(string email)
    {
        using var deliveryTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        string? message;
        while ((message = _factory.EmailService.GetMessage(email)) is null)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(25), deliveryTimeout.Token);
        }

        var match = Regex.Match(message, "<code>([A-Za-z0-9_-]+)</code>");
        Assert.True(match.Success, "Reset code was not found in the recovery email.");
        return match.Groups[1].Value;
    }

    private static Task<HttpResponseMessage> ResetAsync(
        HttpClient client,
        string email,
        string code,
        string newPassword = NewTestPassword)
    {
        return client.PostAsJsonAsync(ResetPath, new PasswordResetRequest
        {
            Email = email,
            Token = code,
            NewPassword = newPassword,
            ConfirmPassword = newPassword
        });
    }

    private static async Task AssertInvalidCodeAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<PasswordResetResult>();
        Assert.NotNull(result);
        Assert.False(result.Succeeded);
        Assert.Equal("Invalid or expired password reset code.", result.Message);
    }
}
