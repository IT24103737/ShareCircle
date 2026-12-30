using System.Net.Mail;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ShareCircle.Domain.Constants;
using ShareCircle.Infrastructure;
using ShareCircle.Infrastructure.Identity;
using ShareCircle.Infrastructure.Persistence;

var builder = Host.CreateApplicationBuilder(args);
if (Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") != "Production" ||
    !builder.Environment.IsProduction() ||
    builder.Configuration["DemoAccount:Confirm"] != "CREATE_VERIFIED_DEMO_ACCOUNT")
    throw new InvalidOperationException("Production environment and explicit demo provisioning confirmation are required.");

var email = builder.Configuration["DemoAccount:Email"]?.Trim();
var phone = builder.Configuration["DemoAccount:Phone"]?.Trim();
var password = builder.Configuration["DemoAccount:Password"];
var firstName = builder.Configuration["DemoAccount:FirstName"]?.Trim();
var lastName = builder.Configuration["DemoAccount:LastName"]?.Trim();
var role = builder.Configuration["DemoAccount:Role"] ?? Roles.User;

if (string.IsNullOrWhiteSpace(email) || !MailAddress.TryCreate(email, out _) ||
    string.IsNullOrWhiteSpace(phone) || !Regex.IsMatch(phone, @"^\+[1-9]\d{7,14}$") ||
    string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(firstName) ||
    string.IsNullOrWhiteSpace(lastName) || (role != Roles.User && role != Roles.Admin))
    throw new InvalidOperationException("Valid demo account settings are required.");

builder.Services.AddInfrastructure(builder.Configuration);
using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();
var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

var pending = await database.Database.GetPendingMigrationsAsync();
if (pending.Any())
    throw new InvalidOperationException("Apply the database migrations before provisioning demo accounts.");

if (await users.FindByEmailAsync(email) is not null ||
    await users.Users.AnyAsync(user => user.PhoneNumber == phone))
    throw new InvalidOperationException("A demo account with this email or phone already exists.");

await IdentitySeeder.SeedRolesAsync(roles);

await using var transaction = await database.Database.BeginTransactionAsync();
var user = new ApplicationUser
{
    Id = Guid.NewGuid(),
    FirstName = firstName,
    LastName = lastName,
    Email = email,
    UserName = email,
    PhoneNumber = phone,
    EmailConfirmed = true,
    PhoneNumberConfirmed = true,
    CreatedAt = DateTime.UtcNow,
    IsActive = true
};

var created = await users.CreateAsync(user, password);
if (!created.Succeeded)
    throw new InvalidOperationException("Account creation failed: " +
        string.Join(", ", created.Errors.Select(error => error.Code)));

var assigned = await users.AddToRoleAsync(user, role);
if (!assigned.Succeeded)
    throw new InvalidOperationException("Role assignment failed.");

await transaction.CommitAsync();
Console.WriteLine($"Demo account created with the {role} role.");
