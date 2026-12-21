using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Api.Alerts;
using NetworkMonitor.Api.Auth;
using NetworkMonitor.Api.Data;
using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Api.Controllers;

[ApiController]
[Route("api/results")]
[Authorize(AuthenticationSchemes = AuthSetup.Checker)]
public class ResultsController(MonitorDb db, DiscordAlerts alerts) : ControllerBase
{
    // The Python checker posts here
    [HttpPost]
    public async Task<IActionResult> Add(NewResult request)
    {
        var device = await db.Devices.FindAsync(request.DeviceId);
        if (device is null)
            return NotFound();

        var result = new CheckResult
        {
            DeviceId = device.Id,
            CheckedAt = DateTimeOffset.UtcNow,
            Success = request.Success,
            ResponseMs = request.ResponseMs,
            Error = request.Error
        };
        db.CheckResults.Add(result);

        var openOutage = await db.Outages.SingleOrDefaultAsync(o => o.DeviceId == device.Id && o.EndedAt == null);
        var newOutage = OutageTracker.Apply(device, openOutage, result);
        if (newOutage is not null)
            db.Outages.Add(newOutage);

        await db.SaveChangesAsync();

        // Only after saving, so a slow Discord can't cost us the result
        if (newOutage is not null)
            await alerts.SendDownAsync(device.Name, newOutage);
        else if (openOutage?.EndedAt is not null)
            await alerts.SendBackAsync(device.Name, openOutage);

        return NoContent();
    }
}
