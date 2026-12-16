using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ShareCircle.Application.Interfaces;
using ShareCircle.Application.Settings;
using ShareCircle.Infrastructure.Identity;
using ShareCircle.Infrastructure.Services;

namespace ShareCircle.API.Extensions;

public static class JwtAuthenticationExtensions
{
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();
        services.AddAuthorization();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((options, jwtOptions) =>
            {
                var settings = jwtOptions.Value;
                options.MapInboundClaims = false;
                options.IncludeErrorDetails = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    RequireSignedTokens = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(settings.SecretKey)),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateIssuer = true,
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience,
                    IgnoreTrailingSlashWhenValidatingAudience = false,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = JwtRegisteredClaimNames.Email,
                    RoleClaimType = JwtTokenService.RoleClaimType
                };
                options.Events = new JwtBearerEvents { OnTokenValidated = ValidateAccountAsync };
            });

        return services;
    }

    private static async Task ValidateAccountAsync(TokenValidatedContext context)
    {
        var principal = context.Principal!;
        if (!Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId) ||
            !Guid.TryParse(principal.FindFirstValue(JwtTokenService.SessionClaimType), out var sessionId))
        {
            context.Fail("Invalid account or session identifier.");
            return;
        }

        var refreshSessions = context.HttpContext.RequestServices.GetRequiredService<IRefreshSessionService>();
        if (!await refreshSessions.IsActiveAsync(sessionId, userId, context.HttpContext.RequestAborted))
        {
            context.Fail("Session is unavailable.");
            return;
        }

        var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user?.Email is null || !user.IsActive || !user.EmailConfirmed || !user.PhoneNumberConfirmed)
        {
            context.Fail("Account is unavailable.");
            return;
        }

        // A valid signature proves what was issued. Authorization uses the current account roles.
        var roles = await userManager.GetRolesAsync(user);
        var claims = principal.Claims.Where(claim => claim.Type is not (
            JwtTokenService.RoleClaimType or
            JwtRegisteredClaimNames.Email or
            JwtRegisteredClaimNames.GivenName or
            JwtRegisteredClaimNames.FamilyName)).ToList();

        claims.Add(new Claim(JwtRegisteredClaimNames.Email, user.Email));
        claims.Add(new Claim(JwtRegisteredClaimNames.GivenName, user.FirstName));
        claims.Add(new Claim(JwtRegisteredClaimNames.FamilyName, user.LastName));
        claims.AddRange(roles.Select(role => new Claim(JwtTokenService.RoleClaimType, role)));

        context.Principal = new ClaimsPrincipal(new ClaimsIdentity(
            claims,
            context.Scheme.Name,
            JwtRegisteredClaimNames.Email,
            JwtTokenService.RoleClaimType));
    }
}
