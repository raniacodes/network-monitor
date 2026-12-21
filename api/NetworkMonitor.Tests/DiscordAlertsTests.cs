using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NetworkMonitor.Api.Alerts;
using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Tests;

public class DiscordAlertsTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    // Stands in for Discord so the tests never message anyone
    private class FakeDiscord(Func<HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<string> Messages { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
            Messages.Add(json.RootElement.GetProperty("content").GetString()!);
            return answer();
        }
    }

    private static DiscordAlerts Create(FakeDiscord discord, string? link = "https://discord.test/hook")
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Discord:WebhookUrl"] = link })
            .Build();
        return new DiscordAlerts(new HttpClient(discord), config, NullLogger<DiscordAlerts>.Instance);
    }

    private static Outage MakeOutage(TimeSpan? lasted = null) =>
        new() { StartedAt = Start, EndedAt = Start + lasted, Reason = "No reply" };

    [Fact]
    public async Task Down_SaysWhatAndWhy()
    {
        var discord = new FakeDiscord(() => new(HttpStatusCode.NoContent));
        await Create(discord).SendDownAsync("Router", MakeOutage());

        Assert.Equal($"**Router is down.** No reply. Started <t:{Start.ToUnixTimeSeconds()}:t>.", Assert.Single(discord.Messages));
    }

    [Theory]
    [InlineData(20, "20 sec")]
    [InlineData(750, "12 min")]
    [InlineData(93900, "26 h 5 min")]
    public async Task Back_SaysHowLongItWasDown(int seconds, string expected)
    {
        var discord = new FakeDiscord(() => new(HttpStatusCode.NoContent));
        await Create(discord).SendBackAsync("Router", MakeOutage(TimeSpan.FromSeconds(seconds)));

        Assert.Equal($"**Router is back.** It was down for {expected}.", Assert.Single(discord.Messages));
    }

    [Fact]
    public async Task NoLink_SendsNothing()
    {
        var discord = new FakeDiscord(() => new(HttpStatusCode.NoContent));
        await Create(discord, link: null).SendDownAsync("Router", MakeOutage());

        Assert.Empty(discord.Messages);
    }

    [Fact]
    public async Task DiscordProblems_DoNotThrow()
    {
        await Create(new FakeDiscord(() => new(HttpStatusCode.InternalServerError))).SendDownAsync("Router", MakeOutage());
        await Create(new FakeDiscord(() => throw new HttpRequestException())).SendDownAsync("Router", MakeOutage());
        await Create(new FakeDiscord(() => throw new TaskCanceledException())).SendDownAsync("Router", MakeOutage());
        await Create(new FakeDiscord(() => new(HttpStatusCode.NoContent)), link: "not a link").SendDownAsync("Router", MakeOutage());
    }
}
