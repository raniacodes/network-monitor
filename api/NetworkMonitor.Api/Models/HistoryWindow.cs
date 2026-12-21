namespace NetworkMonitor.Api.Models;

public enum HistoryRange { Hour, Day, Week }

// Which stretch of time a chart covers and how big each slot in it is
public record HistoryWindow(DateTimeOffset From, DateTimeOffset To, TimeSpan SlotSize)
{
    public int SlotCount => (int)Math.Ceiling((To - From) / SlotSize);

    public DateTimeOffset SlotStart(int slot) => From + slot * SlotSize;

    public static HistoryWindow For(HistoryRange range, DateTimeOffset now)
    {
        var (length, slotSize) = range switch
        {
            HistoryRange.Week => (TimeSpan.FromDays(7), TimeSpan.FromHours(2)),
            HistoryRange.Day => (TimeSpan.FromDays(1), TimeSpan.FromMinutes(15)),
            _ => (TimeSpan.FromHours(1), TimeSpan.FromMinutes(2))
        };

        // Start on a round time, otherwise the slots shift and the line wobbles on every refresh
        var from = now.ToUniversalTime() - length;
        from = from.AddTicks(-(from.Ticks % slotSize.Ticks));
        return new HistoryWindow(from, now, slotSize);
    }
}
