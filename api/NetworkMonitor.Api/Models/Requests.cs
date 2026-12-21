using System.ComponentModel.DataAnnotations;

namespace NetworkMonitor.Api.Models;

// These are separate from the database classes so nobody can send in
// their own FailuresInARow and fake a device being up.

public record NewDevice(
    [Required, StringLength(100)] string Name,
    [Required, StringLength(300)] string Target,
    CheckType CheckType);

public record NewResult(
    int DeviceId,
    bool Success,
    [Range(0, 600_000)] int? ResponseMs,
    [StringLength(500)] string? Error);

public record OutageView(
    int Id,
    string DeviceName,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    string? Reason);

public record DeviceView(
    int Id,
    string Name,
    string Target,
    CheckType CheckType,
    DeviceStatus Status,
    DateTimeOffset? LastCheckedAt,
    int? LastResponseMs,
    string? LastError)
{
    public static DeviceView From(Device d, DateTimeOffset now) => new(
        d.Id, d.Name, d.Target, d.CheckType,
        StatusRules.GetStatus(d.FailuresInARow, d.LastCheckedAt, now),
        d.LastCheckedAt, d.LastResponseMs, d.LastError);
}

public record HistoryPoint(DateTimeOffset Time, double? AverageMs, int? SlowestMs, int Checks, int Failed);

public record HistoryView(
    DateTimeOffset From,
    DateTimeOffset To,
    List<HistoryPoint> Points,
    List<OutageView> Outages);

public record LoginRequest([MaxLength(50)] string Username, [MaxLength(200)] string Password);
