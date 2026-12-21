using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Api.Auth;
using NetworkMonitor.Api.Data;
using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Api.Controllers;

[ApiController]
[Route("api/login")]
public class LoginController(MonitorDb db) : ControllerBase
{
    // The dashboard asks this first to see if it should show the login page
    [HttpGet]
    public IActionResult AmILoggedIn() => NoContent();

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(AuthSetup.LoginLimit)]
    public async Task<IActionResult> LogIn(LoginRequest request)
    {
        var owner = await db.Owners.AsNoTracking().SingleOrDefaultAsync();
        if (owner is null)
            return StatusCode(StatusCodes.Status503ServiceUnavailable);

        // Doesn't say which one was wrong, that would help someone guessing
        if (!OwnerRules.IsLoginCorrect(owner, request.Username, request.Password))
            return Unauthorized();

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, owner.Username), new Claim(AuthSetup.StampClaim, owner.SessionStamp.ToString())],
            AuthSetup.Browser);
        await HttpContext.SignInAsync(
            AuthSetup.Browser, new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = true });
        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> LogOut()
    {
        await HttpContext.SignOutAsync(AuthSetup.Browser);
        return NoContent();
    }
}
