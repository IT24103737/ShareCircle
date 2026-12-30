using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ShareCircle.API;

internal static class DemoAccess
{
    internal const string Scheme = "DemoAccess";
    private const string Page = """
        <!doctype html><html lang="en"><head><meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <title>ShareCircle private demo</title>
        <style>body{font:1rem system-ui,sans-serif;background:#e7f0eb;color:#183333;min-height:100vh;display:grid;place-items:center;margin:0}main{background:white;padding:2rem;border-radius:1rem;max-width:24rem;width:calc(100% - 4rem);box-shadow:0 1rem 3rem #18333320}h1{font-size:2rem;margin-top:0}label,input,button{display:block;width:100%;box-sizing:border-box}input,button{padding:.8rem;margin-top:.5rem;border-radius:.5rem}button{background:#365e57;color:white;border:0;cursor:pointer;margin-top:1rem}</style>
        </head><body><main><h1>ShareCircle</h1><p>This portfolio demo is available to invited visitors.</p>
        <form method="post" action="/demo-access"><label for="passphrase">Demo passphrase</label>
        <input id="passphrase" name="passphrase" type="password" autocomplete="off" required maxlength="200">
        <button type="submit">Enter demo</button></form></main></body></html>
        """;

    internal static void Configure(IServiceCollection services)
    {
        services.AddAuthentication().AddCookie(Scheme, options =>
        {
            options.Cookie.Name = "__Host-sharecircle-demo";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.Path = "/";
            options.SlidingExpiration = false;
            options.ExpireTimeSpan = TimeSpan.FromHours(12);
        });
    }

    internal static void Map(WebApplication app, string passphrase)
    {
        app.MapGet("/demo-access", () => Results.Content(Page, "text/html; charset=utf-8"));
        app.MapPost("/demo-access", async (HttpContext context) =>
        {
            if (!context.Request.HasFormContentType)
                return Results.BadRequest();

            var submitted = (await context.Request.ReadFormAsync())["passphrase"].ToString();
            if (submitted.Length > 200 || !Matches(submitted, passphrase))
                return Results.Content(Page, "text/html; charset=utf-8", statusCode: 401);

            var principal = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "invited-demo-visitor")], Scheme));
            await context.SignInAsync(Scheme, principal);
            return Results.Redirect("/");
        }).RequireRateLimiting("demo-access");
    }

    internal static async Task Gate(HttpContext context, Func<Task> next)
    {
        if (context.Request.Path.Equals("/health/live", StringComparison.OrdinalIgnoreCase) ||
            context.Request.Path.Equals("/health/ready", StringComparison.OrdinalIgnoreCase) ||
            context.Request.Path.Equals("/demo-access", StringComparison.OrdinalIgnoreCase))
        {
            await next();
            return;
        }

        if ((await context.AuthenticateAsync(Scheme)).Succeeded)
        {
            await next();
            return;
        }

        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect("/demo-access");
    }

    private static bool Matches(string submitted, string expected)
    {
        var submittedHash = SHA256.HashData(Encoding.UTF8.GetBytes(submitted));
        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        return CryptographicOperations.FixedTimeEquals(submittedHash, expectedHash);
    }
}
