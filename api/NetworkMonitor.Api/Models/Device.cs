namespace NetworkMonitor.Api.Models;

public enum CheckType
{
    Ping,
    Http,
    Tcp
}

public class Device
{
    public int Id { get; set; }
    public required string Name { get; set; }

    // 192.168.1.1 for Ping, a full URL for Http, 192.168.1.10:1433 for Tcp
    public required string Target { get; set; }
    public CheckType CheckType { get; set; }

    // The latest result is kept here too so the dashboard can load fast
    public int FailuresInARow { get; set; }
    public DateTimeOffset? FailingSince { get; set; }
    public DateTimeOffset? LastCheckedAt { get; set; }
    public int? LastResponseMs { get; set; }
    public string? LastError { get; set; }

    public List<CheckResult> Results { get; set; } = [];
    public List<Outage> Outages { get; set; } = [];
}
