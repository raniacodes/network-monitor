using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Tests;

public class HistoryWindowTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 14, 7, 33, TimeSpan.Zero);

    [Theory]
    [InlineData(HistoryRange.Hour, 2, "2026-12-21T13:06:00Z")]
    [InlineData(HistoryRange.Day, 15, "2026-12-20T14:00:00Z")]
    [InlineData(HistoryRange.Week, 120, "2026-12-14T14:00:00Z")]
    public void StartsOnARoundTime_AndCoversEverythingUpToNow(HistoryRange range, int slotMinutes, string from)
    {
        var window = HistoryWindow.For(range, Now);

        Assert.Equal(TimeSpan.FromMinutes(slotMinutes), window.SlotSize);
        Assert.Equal(DateTimeOffset.Parse(from), window.From);
        Assert.True(window.SlotStart(window.SlotCount - 1) < Now);
        Assert.True(window.SlotStart(window.SlotCount) >= Now);
    }

    [Fact]
    public void AFewSecondsLater_TheSlotsHaveNotMoved()
    {
        Assert.Equal(HistoryWindow.For(HistoryRange.Hour, Now).From, HistoryWindow.For(HistoryRange.Hour, Now.AddSeconds(20)).From);
    }
}
