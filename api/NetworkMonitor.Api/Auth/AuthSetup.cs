using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Api.Data;

namespace NetworkMonitor.Api.Auth;

public static class AuthSetup
{
    public const string Browser = CookieAuthenticationDefaults.AuthenticationScheme;
    public const string Checker = "CheckerKey";
    public const string LoginLimit = "login";
    public const string StampClaim = "stamp";

    public static void AddLogin(this IServiceCollection services)
    {
        services.AddAuthentication(Browser)
            .AddCookie(options =>
            {
                options.Cookie.Name = "NetworkMonitor";
                options.Cookie.HttpOnly = true;
                // Other websites can't make the browser send our cookie
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.ExpireTimeSpan = TimeSpan.FromDays(14);
                options.SlidingExpiration = true;

                // By default these redirect to a login page, but our login page is in React
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnValidatePrincipal = LogOutOldSessions;
            })
            .AddScheme<AuthenticationSchemeOptions, CheckerKeyHandler>(Checker, null);

        // Everything needs a login unless it says otherwise, so a new page can't be left open by accident
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder(Browser).RequireAuthenticatedUser().Build());

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(LoginLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
        });
    }

    private static async Task LogOutOldSessions(CookieValidatePrincipalContext context)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<MonitorDb>();
        var owner = await db.Owners.AsNoTracking().SingleOrDefaultAsync();

        if (owner is null || context.Principal?.FindFirst(StampClaim)?.Value != owner.SessionStamp.ToString())
            context.RejectPrincipal();
    }
}
