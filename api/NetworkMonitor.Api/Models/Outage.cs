namespace NetworkMonitor.Api.Models;

public class Outage
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public Device? Device { get; set; }
    public DateTimeOffset StartedAt { get; set; }

    // Empty while it's still down
    public DateTimeOffset? EndedAt { get; set; }
    public string? Reason { get; set; }
}
