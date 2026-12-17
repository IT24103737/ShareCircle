using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;
using ShareCircle.Application.DTOs.Auth;
using ShareCircle.Domain.Constants;
using ShareCircle.Infrastructure.Identity;
using ShareCircle.IntegrationTests.Fixtures;
using Xunit;

namespace ShareCircle.IntegrationTests.Controllers;

[Collection("Database Integration")]
public class JwtAuthApiTests : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private const string LoginPath = "/api/auth/login";
    private const string RefreshPath = "/api/auth/refresh";
    private const string LogoutPath = "/api/auth/logout";
    private const string MePath = "/api/users/me";
    private const string AdminPath = "/api/users/admin/check";
    private const string TestPassword = "TestPassword@123";

    private readonly DatabaseFixture _database;
    private readonly ShareCircleApiFactory _factory;
    private readonly HttpClient _client;
    private readonly List<Guid> _createdUserIds = [];

    public JwtAuthApiTests(DatabaseFixture database)
    {
        _database = database;
        _factory = new ShareCircleApiFactory(database);
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();

        if (_createdUserIds.Count > 0)
        {
            await using var context = _database.CreateContext();
            await context.Users.Where(user => _createdUserIds.Contains(user.Id)).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Login_ValidCredentials_IssuesAccessTokenAndResetsFailedAttempts()
    {
        var user = await CreateUserAsync();
        using var failedLogin = await LoginAsync(user.Email!, "IncorrectPassword@123");
        Assert.Equal(HttpStatusCode.Unauthorized, failedLogin.StatusCode);

        var login = await SignInAsync(user);
        var jwt = new JsonWebToken(login.AccessToken!);

        Assert.Equal(SecurityAlgorithms.HmacSha256, jwt.Alg);
        Assert.Equal("ShareCircle.API", jwt.Issuer);
        Assert.Equal("ShareCircle.Client", Assert.Single(jwt.Audiences));
        Assert.Equal(user.Id.ToString(), jwt.Subject);
        Assert.Equal(user.Email, jwt.GetClaim(JwtRegisteredClaimNames.Email).Value);
        Assert.Equal(Roles.User, jwt.GetClaim("role").Value);
        Assert.True(Guid.TryParse(jwt.Id, out _));
        Assert.True(Guid.TryParse(jwt.GetClaim("sid").Value, out var sessionId));
        Assert.Equal(TimeSpan.FromMinutes(15), jwt.ValidTo - jwt.IssuedAt);
        Assert.Equal(login.AccessTokenExpiresAt?.UtcDateTime, jwt.ValidTo);

        var nextLogin = await SignInAsync(user);
        Assert.NotEqual(jwt.Id, new JsonWebToken(nextLogin.AccessToken!).Id);

        await using var context = _database.CreateContext();
        var savedUser = await context.Users.SingleAsync(candidate => candidate.Id == user.Id);
        Assert.Equal(0, savedUser.AccessFailedCount);

        var session = await context.RefreshSessions.SingleAsync(candidate => candidate.Id == sessionId);
        var storedToken = await context.RefreshTokens.SingleAsync(token => token.SessionId == sessionId);
        Assert.Equal(user.Id, session.UserId);
        Assert.Equal(TimeSpan.FromDays(7), session.ExpiresAt - session.CreatedAt);
        Assert.Equal(login.RefreshTokenExpiresAt, session.ExpiresAt);
        Assert.True(login.RefreshToken != storedToken.TokenHash);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(login.RefreshToken!))),
            storedToken.TokenHash);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("wrong-password")]
    [InlineData("inactive")]
    [InlineData("locked")]
    [InlineData("unverified-wrong-password")]
    public async Task Login_CredentialFailure_ReturnsGenericUnauthorizedResponse(string scenario)
    {
        var user = scenario == "unknown"
            ? null
            : await CreateUserAsync(
                emailConfirmed: scenario != "unverified-wrong-password",
                active: scenario != "inactive",
                locked: scenario == "locked");
        var email = user?.Email ?? $"{Guid.NewGuid():N}@example.com";
        var password = scenario is "wrong-password" or "unverified-wrong-password"
            ? "IncorrectPassword@123"
            : TestPassword;

        using var response = await LoginAsync(email, password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var result = await ReadFailedLoginAsync(response);
        Assert.Equal("Invalid email or password.", result.Message);
        Assert.False(result.EmailVerificationRequired);
        Assert.False(result.PhoneVerificationRequired);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Login_CorrectCredentialsWithIncompleteVerification_ReturnsForbidden(
        bool emailConfirmed,
        bool phoneConfirmed)
    {
        var user = await CreateUserAsync(emailConfirmed, phoneConfirmed);

        using var response = await LoginAsync(user.Email!);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var result = await ReadFailedLoginAsync(response);
        Assert.Equal(!emailConfirmed, result.EmailVerificationRequired);
        Assert.Equal(!phoneConfirmed, result.PhoneVerificationRequired);
    }

    [Fact]
    public async Task Login_TooManyWrongPasswords_LocksAccount()
    {
        var user = await CreateUserAsync();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var wrongPassword = await LoginAsync(user.Email!, "IncorrectPassword@123");
            Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        }

        using var correctPassword = await LoginAsync(user.Email!);
        Assert.Equal(HttpStatusCode.Unauthorized, correctPassword.StatusCode);
        await ReadFailedLoginAsync(correctPassword);

        await using var context = _database.CreateContext();
        var savedUser = await context.Users.SingleAsync(candidate => candidate.Id == user.Id);
        Assert.True(savedUser.LockoutEnd > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Login_InvalidBody_IsBadRequestAndUsesAuthRateLimit()
    {
        for (var attempt = 0; attempt < 30; attempt++)
        {
            using var response = await LoginAsync("invalid-email", "");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        using var rateLimited = await LoginAsync("invalid-email", "");
        Assert.Equal(HttpStatusCode.TooManyRequests, rateLimited.StatusCode);
    }

    [Theory]
    [InlineData(MePath)]
    [InlineData(AdminPath)]
    public async Task ProtectedEndpoint_MissingToken_ReturnsBearerChallenge(string path)
    {
        using var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Bearer", Assert.Single(response.Headers.WwwAuthenticate).Scheme);
    }

    [Theory]
    [InlineData("malformed")]
    [InlineData("expired")]
    [InlineData("wrong-issuer")]
    [InlineData("wrong-audience")]
    [InlineData("wrong-algorithm")]
    [InlineData("tampered")]
    [InlineData("missing-session")]
    [InlineData("different-user")]
    public async Task Me_InvalidAccessToken_ReturnsUnauthorized(string failure)
    {
        var user = await CreateUserAsync();
        var login = await LoginForSessionAsync(user);
        var subject = failure == "different-user" ? await CreateUserAsync() : user;
        var token = CreateInvalidToken(subject, GetSessionId(login.AccessToken!), failure);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await _client.GetAsync(MePath);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_ValidAccessToken_ReturnsCurrentUser()
    {
        var user = await CreateUserAsync();
        await SignInAsync(user);

        using var response = await _client.GetAsync(MePath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var profile = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(user.Id, profile.GetProperty("userId").GetGuid());
        Assert.Equal(user.Email, profile.GetProperty("email").GetString());
        Assert.Equal(user.FirstName, profile.GetProperty("firstName").GetString());
        Assert.Equal(user.LastName, profile.GetProperty("lastName").GetString());
        Assert.Equal(Roles.User, Assert.Single(profile.GetProperty("roles").EnumerateArray()).GetString());
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Forbidden, HttpStatusCode.OK)]
    [InlineData(true, HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    public async Task AdminCheck_UsesCurrentRolesWithTheSameAccessToken(
        bool isAdmin,
        HttpStatusCode initialStatus,
        HttpStatusCode changedStatus)
    {
        var user = await CreateUserAsync(admin: isAdmin);
        await SignInAsync(user);
        using var initial = await _client.GetAsync(AdminPath);
        Assert.Equal(initialStatus, initial.StatusCode);
        using var initialDashboard = await _client.GetAsync("/api/dashboard/admin");
        Assert.Equal(initialStatus, initialDashboard.StatusCode);
        using var initialAccounts = await _client.GetAsync("/api/dashboard/admin/registered-accounts");
        Assert.Equal(initialStatus, initialAccounts.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var currentUser = await manager.FindByIdAsync(user.Id.ToString());
        Assert.NotNull(currentUser);
        var roleChange = isAdmin
            ? await manager.RemoveFromRoleAsync(currentUser, Roles.Admin)
            : await manager.AddToRoleAsync(currentUser, Roles.Admin);
        Assert.True(roleChange.Succeeded);

        using var changed = await _client.GetAsync(AdminPath);
        Assert.Equal(changedStatus, changed.StatusCode);
        using var changedDashboard = await _client.GetAsync("/api/dashboard/admin");
        Assert.Equal(changedStatus, changedDashboard.StatusCode);
        using var changedAccounts = await _client.GetAsync("/api/dashboard/admin/registered-accounts");
        Assert.Equal(changedStatus, changedAccounts.StatusCode);
        var allowed = isAdmin ? initialDashboard : changedDashboard;
        Assert.True(allowed.Headers.CacheControl?.NoStore);
        var statistics = await allowed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(statistics.GetProperty("registeredAccounts").GetInt32() >= 1);
        Assert.True(statistics.GetProperty("verifiedActiveAccounts").GetInt32() >= 1);
        var accounts = await (isAdmin ? initialAccounts : changedAccounts).Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(accounts.GetProperty("totalCount").GetInt32() >= 1);
        if (!isAdmin) foreach (var (category, total) in new[]
        {
            ("registered-accounts", "registeredAccounts"), ("verified-accounts", "verifiedActiveAccounts"),
            ("available-listings", "availableListings"), ("archived-listings", "archivedListings"),
            ("completed-loans", "completedLoans"), ("completed-donations", "completedDonations"),
            ("completed-exchanges", "completedExchanges"), ("published-reviews", "publishedReviews")
        })
        {
            using var detail = await _client.GetAsync($"/api/dashboard/admin/{category}");
            Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
            var page = await detail.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(statistics.GetProperty(total).GetInt32(), page.GetProperty("totalCount").GetInt32());
        }
    }

    [Theory]
    [InlineData("disabled")]
    [InlineData("deleted")]
    [InlineData("email-unconfirmed")]
    [InlineData("phone-unconfirmed")]
    public async Task Me_AccountBecomesIneligible_RejectsPreviouslyIssuedToken(string change)
    {
        var user = await CreateUserAsync();
        await SignInAsync(user);

        using var scope = _factory.Services.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var currentUser = await manager.FindByIdAsync(user.Id.ToString());
        Assert.NotNull(currentUser);
        currentUser.IsActive = change != "disabled";
        currentUser.EmailConfirmed = change != "email-unconfirmed";
        currentUser.PhoneNumberConfirmed = change != "phone-unconfirmed";
        var update = change == "deleted"
            ? await manager.DeleteAsync(currentUser)
            : await manager.UpdateAsync(currentUser);
        Assert.True(update.Succeeded);

        using var response = await _client.GetAsync(MePath);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_RotatesTokenAndKeepsOriginalSessionExpiration()
    {
        var login = await LoginForSessionAsync(await CreateUserAsync());
        var sessionId = GetSessionId(login.AccessToken!);

        using var response = await PostRefreshTokenAsync(RefreshPath, login.RefreshToken!);
        var tokens = await ReadRefreshAsync(response);

        Assert.True(login.RefreshToken != tokens.RefreshToken);
        Assert.Equal(sessionId, GetSessionId(tokens.AccessToken));
        Assert.Equal(login.RefreshTokenExpiresAt, tokens.RefreshTokenExpiresAt);
        using var profile = await GetProfileAsync(tokens.AccessToken);
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);

        await using var context = _database.CreateContext();
        var history = await context.RefreshTokens.Where(token => token.SessionId == sessionId).ToListAsync();
        Assert.Single(history, token => token.ConsumedAt is not null);
        Assert.Single(history, token => token.ConsumedAt is null);
    }

    [Fact]
    public async Task Refresh_ReusingAnEarlierTokenRevokesTheWholeSession()
    {
        var user = await CreateUserAsync();
        var login = await LoginForSessionAsync(user);
        var otherSession = await LoginForSessionAsync(user);
        using var first = await PostRefreshTokenAsync(RefreshPath, login.RefreshToken!);
        var replacement = await ReadRefreshAsync(first);
        using var second = await PostRefreshTokenAsync(RefreshPath, replacement.RefreshToken);
        var newest = await ReadRefreshAsync(second);

        await AssertRefreshRejectedAsync(login.RefreshToken!);
        await AssertRefreshRejectedAsync(newest.RefreshToken);
        using var oldAccess = await GetProfileAsync(login.AccessToken!);
        using var newAccess = await GetProfileAsync(newest.AccessToken);
        using var otherAccess = await GetProfileAsync(otherSession.AccessToken!);

        Assert.Equal(HttpStatusCode.Unauthorized, oldAccess.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, newAccess.StatusCode);
        Assert.Equal(HttpStatusCode.OK, otherAccess.StatusCode);
    }

    [Fact]
    public async Task Refresh_ConcurrentUseOnlyRotatesOnceAndRevokesTheSession()
    {
        var login = await LoginForSessionAsync(await CreateUserAsync());

        var firstRequest = PostRefreshTokenAsync(RefreshPath, login.RefreshToken!);
        var secondRequest = PostRefreshTokenAsync(RefreshPath, login.RefreshToken!);
        await Task.WhenAll(firstRequest, secondRequest);
        using var first = await firstRequest;
        using var second = await secondRequest;
        HttpResponseMessage[] responses = [first, second];
        var success = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Unauthorized);

        var replacement = await ReadRefreshAsync(success);
        await AssertRefreshRejectedAsync(replacement.RefreshToken);
        using var access = await GetProfileAsync(replacement.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, access.StatusCode);
    }

    [Fact]
    public async Task Refresh_ExpiredSessionRejectsBothTokens()
    {
        var login = await LoginForSessionAsync(await CreateUserAsync());
        var sessionId = GetSessionId(login.AccessToken!);
        await using var context = _database.CreateContext();
        var now = DateTimeOffset.UtcNow;
        await context.RefreshSessions.Where(session => session.Id == sessionId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.ExpiresAt, now.AddSeconds(-1)));

        await AssertRefreshRejectedAsync(login.RefreshToken!);
        using var access = await GetProfileAsync(login.AccessToken!);
        Assert.Equal(HttpStatusCode.Unauthorized, access.StatusCode);
    }

    [Fact]
    public async Task Refresh_AccessTokenExpirationDoesNotOutlastSession()
    {
        var login = await LoginForSessionAsync(await CreateUserAsync());
        var sessionId = GetSessionId(login.AccessToken!);
        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 120);
        await using var context = _database.CreateContext();
        await context.RefreshSessions.Where(session => session.Id == sessionId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.ExpiresAt, expiresAt));

        using var response = await PostRefreshTokenAsync(RefreshPath, login.RefreshToken!);
        var tokens = await ReadRefreshAsync(response);

        Assert.Equal(expiresAt, tokens.RefreshTokenExpiresAt);
        Assert.Equal(expiresAt, tokens.AccessTokenExpiresAt);
        Assert.Equal(expiresAt.UtcDateTime, new JsonWebToken(tokens.AccessToken).ValidTo);
    }

    [Theory]
    [InlineData("disabled")]
    [InlineData("email-unconfirmed")]
    [InlineData("phone-unconfirmed")]
    public async Task Refresh_IneligibleAccountRevokesTheSession(string change)
    {
        var user = await CreateUserAsync();
        var login = await LoginForSessionAsync(user);
        await using var context = _database.CreateContext();
        await context.Users.Where(candidate => candidate.Id == user.Id).ExecuteUpdateAsync(setters => setters
            .SetProperty(candidate => candidate.IsActive, change != "disabled")
            .SetProperty(candidate => candidate.EmailConfirmed, change != "email-unconfirmed")
            .SetProperty(candidate => candidate.PhoneNumberConfirmed, change != "phone-unconfirmed"));

        await AssertRefreshRejectedAsync(login.RefreshToken!);
        var sessionId = GetSessionId(login.AccessToken!);
        var session = await context.RefreshSessions.SingleAsync(candidate => candidate.Id == sessionId);
        Assert.NotNull(session.RevokedAt);
    }

    [Theory]
    [InlineData(RefreshPath)]
    [InlineData(LogoutPath)]
    public async Task RefreshAndLogout_MissingToken_ReturnsBadRequest(string path)
    {
        using var response = await _client.PostAsJsonAsync(path, new { });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Logout_RevokesOnlyTheRequestedSessionAndIsIdempotent()
    {
        var user = await CreateUserAsync();
        var login = await LoginForSessionAsync(user);
        var otherSession = await LoginForSessionAsync(user);
        var unknownToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        await AssertRefreshRejectedAsync(unknownToken);
        using var unknownLogout = await PostRefreshTokenAsync(LogoutPath, unknownToken);
        Assert.Equal(HttpStatusCode.NoContent, unknownLogout.StatusCode);

        using var before = await GetProfileAsync(login.AccessToken!);
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        using var logout = await PostRefreshTokenAsync(LogoutPath, login.RefreshToken!);
        using var retry = await PostRefreshTokenAsync(LogoutPath, login.RefreshToken!);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, retry.StatusCode);
        await AssertRefreshRejectedAsync(login.RefreshToken!);

        using var revoked = await GetProfileAsync(login.AccessToken!);
        Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
        using var unaffected = await PostRefreshTokenAsync(RefreshPath, otherSession.RefreshToken!);
        await ReadRefreshAsync(unaffected);
    }

    [Fact]
    public async Task Logout_RacingWithRefreshLeavesTheSessionRevoked()
    {
        var login = await LoginForSessionAsync(await CreateUserAsync());
        var refreshRequest = PostRefreshTokenAsync(RefreshPath, login.RefreshToken!);
        var logoutRequest = PostRefreshTokenAsync(LogoutPath, login.RefreshToken!);
        await Task.WhenAll(refreshRequest, logoutRequest);
        using var refresh = await refreshRequest;
        using var logout = await logoutRequest;
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        if (refresh.StatusCode == HttpStatusCode.OK)
        {
            var rotated = await ReadRefreshAsync(refresh);
            await AssertRefreshRejectedAsync(rotated.RefreshToken);
            using var rotatedAccess = await GetProfileAsync(rotated.AccessToken);
            Assert.Equal(HttpStatusCode.Unauthorized, rotatedAccess.StatusCode);
        }
        else
        {
            Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        }

        using var access = await GetProfileAsync(login.AccessToken!);
        Assert.Equal(HttpStatusCode.Unauthorized, access.StatusCode);
    }

    [Fact]
    public async Task BrowserSession_RotatesCookieWithoutExposingRefreshTokenAndRevokesOnLogout()
    {
        var user = await CreateUserAsync();
        _client.DefaultRequestHeaders.Add("X-ShareCircle-Browser", "1");
        _client.DefaultRequestHeaders.Add("Sec-Fetch-Site", "same-origin");

        using var login = await _client.PostAsJsonAsync("/api/auth/browser/login",
            new LoginRequest { Email = user.Email!, Password = TestPassword });
        var loginAccess = await ReadBrowserAccessTokenAsync(login);
        var originalCookie = ReadBrowserCookie(login);
        Assert.True(originalCookie.Expires > DateTimeOffset.UtcNow);

        using var refresh = await _client.PostAsync("/api/auth/browser/refresh", null);
        var renewedAccess = await ReadBrowserAccessTokenAsync(refresh);
        var renewedCookie = ReadBrowserCookie(refresh);
        Assert.True(originalCookie.Value != renewedCookie.Value);
        Assert.Equal(originalCookie.Expires, renewedCookie.Expires);
        using var authenticated = await GetProfileAsync(renewedAccess);
        Assert.Equal(HttpStatusCode.OK, authenticated.StatusCode);

        using var logout = await _client.PostAsync("/api/auth/browser/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.True(ReadBrowserCookie(logout).Expires <= DateTimeOffset.UtcNow);

        using var loggedOut = await _client.PostAsync("/api/auth/browser/refresh", null);
        Assert.Equal(HttpStatusCode.Unauthorized, loggedOut.StatusCode);
        using var revoked = await GetProfileAsync(loginAccess);
        Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
    }

    [Theory]
    [InlineData("login")]
    [InlineData("refresh")]
    [InlineData("logout")]
    public async Task BrowserSession_RejectsMissingHeaderAndCrossOriginRequests(string action)
    {
        var user = await CreateUserAsync();
        var path = $"/api/auth/browser/{action}";
        var login = new LoginRequest { Email = user.Email!, Password = TestPassword };
        using var missingHeader = await _client.PostAsJsonAsync(path, login);
        Assert.Equal(HttpStatusCode.Forbidden, missingHeader.StatusCode);

        _client.DefaultRequestHeaders.Add("X-ShareCircle-Browser", "1");
        _client.DefaultRequestHeaders.Add("Sec-Fetch-Site", "same-site");
        using var unrelatedOrigin = await _client.PostAsJsonAsync(path, login);
        Assert.Equal(HttpStatusCode.Forbidden, unrelatedOrigin.StatusCode);
        Assert.False(unrelatedOrigin.Headers.Contains("Set-Cookie"));
    }

    private static async Task<string> ReadBrowserAccessTokenAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(payload.TryGetProperty("refreshToken", out _));
        Assert.False(payload.TryGetProperty("refreshTokenExpiresAt", out _));
        return payload.GetProperty("accessToken").GetString()!;
    }

    private static SetCookieHeaderValue ReadBrowserCookie(HttpResponseMessage response)
    {
        var cookie = SetCookieHeaderValue.Parse(Assert.Single(response.Headers.GetValues("Set-Cookie")));
        Assert.Equal("__Host-ShareCircleRefresh", cookie.Name.ToString());
        Assert.Equal("/", cookie.Path.ToString());
        Assert.False(cookie.Domain.HasValue);
        Assert.True(cookie.HttpOnly);
        Assert.True(cookie.Secure);
        Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
        return cookie;
    }

    private async Task<ApplicationUser> CreateUserAsync(
        bool emailConfirmed = true,
        bool phoneConfirmed = true,
        bool active = true,
        bool locked = false,
        bool admin = false)
    {
        using var scope = _factory.Services.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var userId = Guid.NewGuid();
        var email = $"{userId:N}@example.com";
        var user = new ApplicationUser
        {
            Id = userId,
            Email = email,
            UserName = email,
            FirstName = "Test",
            LastName = "Member",
            PhoneNumber = $"+1202{RandomNumberGenerator.GetInt32(1000000, 10000000)}",
            EmailConfirmed = emailConfirmed,
            PhoneNumberConfirmed = phoneConfirmed,
            IsActive = active,
            LockoutEnd = locked ? DateTimeOffset.UtcNow.AddMinutes(15) : null
        };

        _createdUserIds.Add(userId);
        Assert.True((await manager.CreateAsync(user, TestPassword)).Succeeded);
        Assert.True((await manager.AddToRoleAsync(user, Roles.User)).Succeeded);
        if (admin)
        {
            Assert.True((await manager.AddToRoleAsync(user, Roles.Admin)).Succeeded);
        }

        return user;
    }

    private Task<HttpResponseMessage> LoginAsync(string email, string password = TestPassword)
    {
        return _client.PostAsJsonAsync(LoginPath, new LoginRequest { Email = email, Password = password });
    }

    private async Task<LoginResponse> SignInAsync(ApplicationUser user)
    {
        var result = await LoginForSessionAsync(user);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.AccessToken);
        return result;
    }

    private async Task<LoginResponse> LoginForSessionAsync(ApplicationUser user)
    {
        using var response = await LoginAsync(user.Email!);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(result);
        Assert.True(result.Succeeded);
        Assert.True(!string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.True(!string.IsNullOrWhiteSpace(result.RefreshToken));
        Assert.NotNull(result.RefreshTokenExpiresAt);
        return result;
    }

    private static async Task<LoginResponse> ReadFailedLoginAsync(HttpResponseMessage response)
    {
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(result);
        Assert.False(result.Succeeded);
        Assert.True(result.AccessToken is null);
        Assert.Null(result.AccessTokenExpiresAt);
        Assert.True(result.RefreshToken is null);
        Assert.Null(result.RefreshTokenExpiresAt);
        return result;
    }

    private Task<HttpResponseMessage> PostRefreshTokenAsync(string path, string refreshToken)
    {
        return _client.PostAsJsonAsync(path, new RefreshTokenRequest { RefreshToken = refreshToken });
    }

    private async Task<HttpResponseMessage> GetProfileAsync(string accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, MePath);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return await _client.SendAsync(request);
    }

    private async Task AssertRefreshRejectedAsync(string refreshToken)
    {
        using var response = await PostRefreshTokenAsync(RefreshPath, refreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Invalid or expired refresh token.", payload.GetProperty("message").GetString());
        Assert.False(payload.TryGetProperty("accessToken", out _));
        Assert.False(payload.TryGetProperty("refreshToken", out _));
    }

    private static async Task<SessionTokenResult> ReadRefreshAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var result = await response.Content.ReadFromJsonAsync<SessionTokenResult>();
        Assert.NotNull(result);
        Assert.True(!string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.True(!string.IsNullOrWhiteSpace(result.RefreshToken));
        return result;
    }

    private static Guid GetSessionId(string accessToken)
    {
        return Guid.Parse(new JsonWebToken(accessToken).GetClaim("sid").Value);
    }

    private string CreateInvalidToken(ApplicationUser user, Guid sessionId, string failure)
    {
        if (failure == "malformed")
        {
            return "malformed-token";
        }

        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = user.Id.ToString()
        };
        if (failure != "missing-session")
        {
            claims["sid"] = sessionId.ToString();
        }

        var now = DateTime.UtcNow;
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = failure == "wrong-issuer" ? "Other.API" : "ShareCircle.API",
            Audience = failure == "wrong-audience" ? "Other.Client" : "ShareCircle.Client",
            IssuedAt = now.AddMinutes(-2),
            NotBefore = now.AddMinutes(-2),
            Expires = failure == "expired" ? now.AddMinutes(-1) : now.AddMinutes(15),
            Claims = claims,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(_factory.JwtSigningKey),
                failure == "wrong-algorithm" ? SecurityAlgorithms.HmacSha256Signature : SecurityAlgorithms.HmacSha256)
        });

        if (failure == "tampered")
        {
            var signatureStart = token.LastIndexOf('.') + 1;
            var replacement = token[signatureStart] == 'A' ? 'B' : 'A';
            token = token[..signatureStart] + replacement + token[(signatureStart + 1)..];
        }

        return token;
    }
}
