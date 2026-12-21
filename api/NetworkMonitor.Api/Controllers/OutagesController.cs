using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Api.Data;
using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Api.Controllers;

[ApiController]
[Route("api/outages")]
public class OutagesController(MonitorDb db) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<OutageView>> GetLatest() =>
        await db.Outages
            .OrderByDescending(o => o.StartedAt)
            .Take(50)
            .Select(o => new OutageView(o.Id, o.Device!.Name, o.StartedAt, o.EndedAt, o.Reason))
            .ToListAsync();
}
