using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Api.Auth;
using NetworkMonitor.Api.Data;
using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Api.Controllers;

[ApiController]
[Route("api/devices")]
public class DevicesController(MonitorDb db) : ControllerBase
{
    // The checker needs this list too
    [HttpGet]
    [Authorize(AuthenticationSchemes = $"{AuthSetup.Browser},{AuthSetup.Checker}")]
    public async Task<IEnumerable<DeviceView>> GetAll()
    {
        var devices = await db.Devices.AsNoTracking().OrderBy(d => d.Name).ToListAsync();
        var now = DateTimeOffset.UtcNow;
        return devices.Select(d => DeviceView.From(d, now));
    }

    [HttpPost]
    public async Task<ActionResult<DeviceView>> Add(NewDevice request)
    {
        var target = request.Target.Trim();
        if (!TargetRules.IsValid(target, request.CheckType))
        {
            ModelState.AddModelError(nameof(request.Target), request.CheckType switch
            {
                CheckType.Http => "Enter a full address starting with http:// or https://",
                CheckType.Tcp => "Enter an address and a port, like 192.168.1.10:1433",
                _ => "Enter a host name or an IP address like 192.168.1.1"
            });
            return ValidationProblem();
        }

        var device = new Device { Name = request.Name.Trim(), Target = target, CheckType = request.CheckType };
        db.Devices.Add(device);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), DeviceView.From(device, DateTimeOffset.UtcNow));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Remove(int id)
    {
        // Deletes its history too
        var removed = await db.Devices.Where(d => d.Id == id).ExecuteDeleteAsync();
        return removed == 0 ? NotFound() : NoContent();
    }
}
