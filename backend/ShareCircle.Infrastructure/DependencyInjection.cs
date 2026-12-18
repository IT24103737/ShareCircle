using ShareCircle.Application.Settings;
using ShareCircle.Application.Interfaces;
using ShareCircle.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShareCircle.Infrastructure.Identity;
using ShareCircle.Infrastructure.Persistence;

namespace ShareCircle.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Database connection string is not configured.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddOptions<JwtSettings>()
            .Bind(configuration.GetSection(JwtSettings.SectionName))
            .Validate(settings =>
                !string.IsNullOrWhiteSpace(settings.SecretKey) &&
                Convert.TryFromBase64String(settings.SecretKey, stackalloc byte[32], out var bytesWritten) &&
                bytesWritten == 32,
                "Jwt:SecretKey must be a Base64-encoded 32-byte key.")
            .Validate(settings =>
                !string.IsNullOrWhiteSpace(settings.Issuer) &&
                !string.IsNullOrWhiteSpace(settings.Audience) &&
                settings.AccessTokenExpirationMinutes > 0 &&
                settings.RefreshTokenExpirationDays > 0,
                "JWT issuer, audience and positive access and refresh token lifetimes are required.")
            .ValidateOnStart();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IRefreshSessionService, RefreshSessionService>();
        services.AddScoped<IItemCatalogService, ItemCatalogService>();
        services.AddScoped<IPublicProfileService, PublicProfileService>();
        services.AddScoped<IBorrowRequestService, BorrowRequestService>();
        services.AddScoped<IBorrowHandoverQrService, BorrowHandoverQrService>();
        services.AddScoped<IDonationRequestService, DonationRequestService>();
        services.AddScoped<IExchangeRequestService, ExchangeRequestService>();
        services.AddScoped<IMemberNotificationService, MemberNotificationService>();
        services.AddScoped<IMessageService, MessageService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IMemberDashboardService, MemberDashboardService>();
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        services.AddScoped<IModerationService, ModerationService>();
        services.AddScoped<ICommunityRequestService, CommunityRequestService>();

        // Register Data Protection services
        services.AddDataProtection();

        // Configure ASP.NET Core Identity
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            // Password security
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;

            // Account lockout
            options.Lockout.DefaultLockoutTimeSpan =
                TimeSpan.FromMinutes(15);

            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers = true;

            // User settings
            options.User.RequireUniqueEmail = true;
            options.Tokens.PasswordResetTokenProvider = PasswordRecoveryTokenOptions.ProviderName;
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders()
        .AddTokenProvider<PasswordRecoveryTokenProvider>(PasswordRecoveryTokenOptions.ProviderName);

        services.AddSingleton<PasswordRecoveryEmailQueue>();
        services.AddHostedService<PasswordRecoveryEmailWorker>();
        services.AddScoped<IPasswordRecoveryService, PasswordRecoveryService>();
// Register application services
services.AddScoped<IAuthService, AuthService>();
services.Configure<OtpSettings>(
    configuration.GetSection(OtpSettings.SectionName));

services.AddScoped<IOtpService, OtpService>();

services.AddScoped<
    IVerificationChallengeService,
    VerificationChallengeService>();
    services.Configure<EmailSettings>(
    configuration.GetSection(EmailSettings.SectionName));

services.AddScoped<IEmailService, SmtpEmailService>();
services.AddScoped<ISmsService, DevelopmentSmsService>();
services.Configure<OnboardingSettings>(
    configuration.GetSection(OnboardingSettings.SectionName));

services.AddScoped<
    IOnboardingSessionService,
    OnboardingSessionService>();
    services.AddScoped<
    IAccountVerificationService,
    AccountVerificationService>();
        return services;
    }
}
