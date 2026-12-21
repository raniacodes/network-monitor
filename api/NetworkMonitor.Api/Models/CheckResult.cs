namespace NetworkMonitor.Api.Models;

public class CheckResult
{
    public long Id { get; set; }
    public int DeviceId { get; set; }
    public DateTimeOffset CheckedAt { get; set; }
    public bool Success { get; set; }
    public int? ResponseMs { get; set; }
    public string? Error { get; set; }
}
