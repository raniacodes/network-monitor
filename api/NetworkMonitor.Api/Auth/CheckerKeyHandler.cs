using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NetworkMonitor.Api.Data;

namespace NetworkMonitor.Api.Auth;

// The checker can't type in a password, so it sends a key with every request
public class CheckerKeyHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    MonitorDb db) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string HeaderName = "X-Checker-Key";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var key = Request.Headers[HeaderName].ToString();
        if (key == "")
            return AuthenticateResult.NoResult();

        var owner = await db.Owners.AsNoTracking().SingleOrDefaultAsync();
        if (owner is null || !OwnerRules.IsCheckerKey(owner, key))
            return AuthenticateResult.Fail("Wrong key");

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "checker")], Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name));
    }
}
