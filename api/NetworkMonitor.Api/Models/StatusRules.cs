namespace NetworkMonitor.Api.Models;

public enum DeviceStatus
{
    Unknown,
    Up,
    Failing,
    Down
}

public static class StatusRules
{
    // Wifi drops a ping now and then, so one miss isn't enough
    public const int FailuresBeforeDown = 3;

    // If the checker crashes we don't want everything stuck on green
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(2);

    public static DeviceStatus GetStatus(int failuresInARow, DateTimeOffset? lastCheckedAt, DateTimeOffset now)
    {
        if (lastCheckedAt is null || now - lastCheckedAt > StaleAfter)
            return DeviceStatus.Unknown;

        if (failuresInARow >= FailuresBeforeDown)
            return DeviceStatus.Down;

        return failuresInARow > 0 ? DeviceStatus.Failing : DeviceStatus.Up;
    }
}
