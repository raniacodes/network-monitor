using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Api.Alerts;

public class DiscordAlerts(HttpClient http, IConfiguration config, ILogger<DiscordAlerts> logger)
{
    public Task SendDownAsync(string deviceName, Outage outage) =>
        SendAsync($"**{deviceName} is down.** {outage.Reason}. Started {ClockTime(outage.StartedAt)}.");

    public Task SendBackAsync(string deviceName, Outage outage) =>
        SendAsync($"**{deviceName} is back.** It was down for {HowLong(outage.EndedAt!.Value - outage.StartedAt)}.");

    private async Task SendAsync(string message)
    {
        // No link set up just means alerts are off
        var link = config["Discord:WebhookUrl"];
        if (string.IsNullOrWhiteSpace(link))
            return;

        try
        {
            var response = await http.PostAsJsonAsync(link, new
            {
                content = message,
                // Stops a device named "@everyone" from pinging the whole server
                allowed_mentions = new { parse = Array.Empty<string>() }
            });

            if (!response.IsSuccessStatusCode)
                logger.LogWarning("Discord didn't take the alert, it answered {Status}", (int)response.StatusCode);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidOperationException or UriFormatException)
        {
            // Missing an alert is bad but losing the check result would be worse.
            // Don't log the link, anyone who has it can post to the channel.
            logger.LogWarning("Couldn't send the Discord alert ({Error})", e.GetType().Name);
        }
    }

    // Discord shows this in whatever time zone the reader is in
    private static string ClockTime(DateTimeOffset time) => $"<t:{time.ToUnixTimeSeconds()}:t>";

    private static string HowLong(TimeSpan time)
    {
        if (time.TotalMinutes < 1) return $"{(int)time.TotalSeconds} sec";
        if (time.TotalHours < 1) return $"{(int)time.TotalMinutes} min";
        return $"{(int)time.TotalHours} h {time.Minutes} min";
    }
}
