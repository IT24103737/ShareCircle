using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShareCircle.Application.DTOs.Auth;
using ShareCircle.Application.Interfaces;
using ShareCircle.Domain.Constants;
using ShareCircle.Infrastructure.Identity;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly IOnboardingSessionService _onboarding;
    private readonly IRefreshSessionService _refreshSessions;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context,
        IOnboardingSessionService onboarding,
        IRefreshSessionService refreshSessions)
    {
        _userManager = userManager;
        _context = context;
        _onboarding = onboarding;
        _refreshSessions = refreshSessions;
    }

    public async Task<RegisterResponse> RegisterAsync(
        RegisterRequest request)
    {
        var email = request.Email.Trim();
        var phoneNumber = request.PhoneNumber.Trim();

        var existingUser =
            await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            return RegistrationFailed();
        }

        var phoneExists = await _userManager.Users
            .AnyAsync(user => user.PhoneNumber == phoneNumber);

        if (phoneExists)
        {
            return RegistrationFailed();
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            UserName = email,
            PhoneNumber = phoneNumber,
            EmailConfirmed = false,
            PhoneNumberConfirmed = false,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        await using (var transaction =
            await _context.Database.BeginTransactionAsync())
        {
            try
            {
                var result = await _userManager.CreateAsync(
                    user,
                    request.Password);

                if (!result.Succeeded)
                {
                    return new RegisterResponse
                    {
                        Succeeded = false,
                        Message = "Registration failed.",
                        Errors = result.Errors
                            .Select(error => error.Description)
                            .ToArray()
                    };
                }

                var roleResult =
                    await _userManager.AddToRoleAsync(
                        user,
                        Roles.User);

                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    return RegistrationFailed();
                }

                await transaction.CommitAsync();
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                _context.ChangeTracker.Clear();

                return RegistrationFailed();
            }
        }

        return await CreateOnboardingResponseAsync(user);
    }

    public async Task<LoginResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await ValidateCredentialsAsync(request);

        if (user?.Email is null ||
            !(await _userManager.ResetAccessFailedCountAsync(user)).Succeeded)
        {
            return LoginFailed();
        }

        if (!user.EmailConfirmed || !user.PhoneNumberConfirmed)
        {
            return new LoginResponse
            {
                Message = "Please complete account verification.",
                EmailVerificationRequired = !user.EmailConfirmed,
                PhoneVerificationRequired = !user.PhoneNumberConfirmed
            };
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var currentUser = await _context.LockUserAsync(user.Id, cancellationToken);
        if (currentUser?.Email is null || !currentUser.IsActive ||
            !currentUser.EmailConfirmed || !currentUser.PhoneNumberConfirmed ||
            currentUser.SecurityStamp != user.SecurityStamp)
        {
            return LoginFailed();
        }

        var roles = await _userManager.GetRolesAsync(currentUser);
        var tokens = await _refreshSessions.CreateAsync(currentUser.Id, currentUser.Email, roles, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new LoginResponse
        {
            Succeeded = true,
            Message = "Login successful.",
            AccessToken = tokens.AccessToken,
            AccessTokenExpiresAt = tokens.AccessTokenExpiresAt,
            RefreshToken = tokens.RefreshToken,
            RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt
        };
    }

    public async Task<RegisterResponse> ResumeOnboardingAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await ValidateCredentialsAsync(request);

        if (user is null || (user.EmailConfirmed && user.PhoneNumberConfirmed))
        {
            return ResumeFailed();
        }

        var resetResult =
            await _userManager.ResetAccessFailedCountAsync(user);

        if (!resetResult.Succeeded)
        {
            return ResumeFailed();
        }

        return await CreateOnboardingResponseAsync(
            user,
            cancellationToken);
    }

    private async Task<ApplicationUser?> ValidateCredentialsAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user is null || !user.IsActive)
        {
            return null;
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return null;
        }

        var passwordValid =
            await _userManager.CheckPasswordAsync(
                user,
                request.Password);

        if (!passwordValid)
        {
            if (await _userManager.GetLockoutEnabledAsync(user))
            {
                await _userManager.AccessFailedAsync(user);
            }

            return null;
        }

        return user;
    }

    private async Task<RegisterResponse>
        CreateOnboardingResponseAsync(
            ApplicationUser user,
            CancellationToken cancellationToken = default)
    {
        var response = new RegisterResponse
        {
            Succeeded = true,
            Message = "Please complete account verification.",
            UserId = user.Id,
            Email = user.Email,
            EmailVerificationRequired = !user.EmailConfirmed,
            PhoneVerificationRequired = !user.PhoneNumberConfirmed
        };

        try
        {
            var session = await _onboarding.CreateAsync(
                user.Id,
                user.SecurityStamp,
                cancellationToken);

            response.OnboardingToken = session.Token;
            response.OnboardingExpiresAt = session.ExpiresAt;
        }
        catch (Exception exception) when (
            exception is DbUpdateException ||
            exception is Npgsql.PostgresException ||
            exception is InvalidOperationException)
        {
            response.Message =
                "Account exists. Please resume verification using your credentials.";
        }

        return response;
    }

    private static RegisterResponse RegistrationFailed()
    {
        return new RegisterResponse
        {
            Succeeded = false,
            Message = "Unable to complete registration."
        };
    }

    private static RegisterResponse ResumeFailed()
    {
        return new RegisterResponse
        {
            Succeeded = false,
            Message = "Unable to resume account verification."
        };
    }

    private static LoginResponse LoginFailed() => new() { Message = "Invalid email or password." };
}
