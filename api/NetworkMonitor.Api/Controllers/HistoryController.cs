using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Api.Data;
using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Api.Controllers;

[ApiController]
[Route("api/devices/{id:int}/history")]
public class HistoryController(MonitorDb db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<HistoryView>> Get(int id, HistoryRange range = HistoryRange.Hour)
    {
        if (!await db.Devices.AnyAsync(d => d.Id == id))
            return NotFound();

        var window = HistoryWindow.For(range, DateTimeOffset.UtcNow);
        var slotSeconds = (int)window.SlotSize.TotalSeconds;

        // A week is around 20,000 checks, so let SQL Server do the averaging
        var slots = await db.CheckResults
            .Where(r => r.DeviceId == id && r.CheckedAt >= window.From && r.CheckedAt < window.To)
            .GroupBy(r => EF.Functions.DateDiffSecond(window.From, r.CheckedAt) / slotSeconds)
            .Select(g => new
            {
                Slot = g.Key,
                Average = g.Average(r => r.ResponseMs),
                Slowest = g.Max(r => r.ResponseMs),
                Checks = g.Count(),
                Failed = g.Count(r => !r.Success)
            })
            .ToDictionaryAsync(s => s.Slot);

        // Empty slots stay in so the chart shows a gap instead of joining the dots across it
        var points = Enumerable.Range(0, window.SlotCount).Select(i =>
        {
            var slot = slots.GetValueOrDefault(i);
            return new HistoryPoint(window.SlotStart(i), slot?.Average, slot?.Slowest, slot?.Checks ?? 0, slot?.Failed ?? 0);
        });

        var outages = await db.Outages
            .Where(o => o.DeviceId == id && o.StartedAt < window.To && (o.EndedAt == null || o.EndedAt > window.From))
            .OrderBy(o => o.StartedAt)
            .Select(o => new OutageView(o.Id, o.Device!.Name, o.StartedAt, o.EndedAt, o.Reason))
            .ToListAsync();

        return new HistoryView(window.From, window.To, points.ToList(), outages);
    }
}
