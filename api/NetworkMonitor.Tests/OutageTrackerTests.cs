using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Tests;

public class OutageTrackerTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    private readonly Device _device = new() { Id = 1, Name = "Router", Target = "192.168.1.1" };
    private Outage? _open;

    // Runs one check the same way the controller does
    private Outage? Check(bool success, int seconds)
    {
        var started = OutageTracker.Apply(_device, _open, new CheckResult
        {
            DeviceId = 1,
            CheckedAt = Start.AddSeconds(seconds),
            Success = success,
            Error = success ? null : "No reply"
        });
        _open = started ?? (_open?.EndedAt is null ? _open : null);
        return started;
    }

    [Fact]
    public void TwoMisses_ThenBack_IsNotAnOutage()
    {
        Assert.Null(Check(false, 0));
        Assert.Null(Check(false, 30));
        Assert.Null(Check(true, 60));
        Assert.Null(Check(false, 90));
    }

    [Fact]
    public void ThirdMiss_StartsAnOutage_FromTheFirstMiss()
    {
        Check(false, 0);
        Check(false, 30);
        var outage = Check(false, 60);

        Assert.NotNull(outage);
        Assert.Equal(Start, outage.StartedAt);
        Assert.Equal("No reply", outage.Reason);
        Assert.Null(outage.EndedAt);
    }

    [Fact]
    public void StillDown_DoesNotStartASecondOutage()
    {
        Check(false, 0);
        Check(false, 30);
        Check(false, 60);

        Assert.Null(Check(false, 90));
        // Even if the checker was off for ten minutes in the middle of it
        Assert.Null(Check(false, 690));
    }

    [Fact]
    public void ComingBack_EndsTheOutage()
    {
        Check(false, 0);
        Check(false, 30);
        var outage = Check(false, 60)!;
        Check(true, 90);

        Assert.Equal(Start.AddSeconds(90), outage.EndedAt);
        Assert.Equal(0, _device.FailuresInARow);
    }

    [Fact]
    public void MissesFromBeforeAGap_DoNotCount()
    {
        Check(false, 0);
        Check(false, 30);

        // Checker was off for an hour
        Assert.Null(Check(false, 3630));
        Assert.Null(Check(false, 3660));
        Assert.Equal(Start.AddSeconds(3630), Check(false, 3690)!.StartedAt);
    }
}
