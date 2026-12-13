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

    public AuthService(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    public async Task<RegisterResponse> RegisterAsync(
        RegisterRequest request)
    {
        var email = request.Email.Trim();
        var phoneNumber = request.PhoneNumber.Trim();

        // Check whether the email is already registered
        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            return new RegisterResponse
            {
                Succeeded = false,
                Message = "Registration failed.",
                Errors = new[]
                {
                    "Unable to register with the provided email."
                }
            };
        }

        // Check whether the phone number is already registered
        var phoneExists = await _userManager.Users
            .AnyAsync(user => user.PhoneNumber == phoneNumber);

        if (phoneExists)
        {
            return new RegisterResponse
            {
                Succeeded = false,
                Message = "Registration failed.",
                Errors = new[]
                {
                    "Unable to register with the provided phone number."
                }
            };
        }

        // Create the user entity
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

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            // Create the user with a securely hashed password
            var result = await _userManager.CreateAsync(
                user, request.Password);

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

            // Assign the default User role
            var roleResult = await _userManager.AddToRoleAsync(
                user, Roles.User);

            if (!roleResult.Succeeded)
            {
                await transaction.RollbackAsync();

                return new RegisterResponse
                {
                    Succeeded = false,
                    Message = "Unable to complete registration."
                };
            }

            await transaction.CommitAsync();

            return new RegisterResponse
            {
                Succeeded = true,
                Message = "Registration successful. Please verify your email and phone number.",
                UserId = user.Id,
                Email = user.Email,
                EmailVerificationRequired = true,
                PhoneVerificationRequired = true
            };
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            return new RegisterResponse
            {
                Succeeded = false,
                Message = "Unable to complete registration."
            };
        }
    }
}