using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NetworkMonitor.Api.Auth;
using NetworkMonitor.Api.Data;
using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Tests;

// Starts the real API with an in-memory database and tries to get in
public sealed class LoginTests : IDisposable
{
    private const string Password = "correct horse battery";

    private readonly WebApplicationFactory<Program> _api;
    private readonly string _checkerKey;

    public LoginTests()
    {
        var dbName = Guid.NewGuid().ToString();
        _api = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            // Not Development, so it can't pick up a real Discord link
            host.UseEnvironment("Testing");
            host.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<MonitorDb>>();
                services.RemoveAll<IDbContextOptionsConfiguration<MonitorDb>>();
                services.AddDbContext<MonitorDb>(o => o.UseInMemoryDatabase(dbName));
            });
        });

        var owner = new Owner { Username = "rania" };
        OwnerRules.SetPassword(owner, Password);
        _checkerKey = OwnerRules.SetNewCheckerKey(owner);
        UseDb(db => db.Owners.Add(owner));
    }

    public void Dispose() => _api.Dispose();

    private void UseDb(Action<MonitorDb> change)
    {
        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MonitorDb>();
        change(db);
        db.SaveChanges();
    }

    private static Task<HttpResponseMessage> LogIn(HttpClient client, string username = "rania", string password = Password) =>
        client.PostAsJsonAsync("/api/login", new { username, password });

    private HttpClient CreateChecker(string key)
    {
        var client = _api.CreateClient();
        client.DefaultRequestHeaders.Add(CheckerKeyHandler.HeaderName, key);
        return client;
    }

    private static readonly object SomeDevice = new { name = "Router", target = "192.168.1.1", checkType = "Ping" };

    [Theory]
    [InlineData("GET", "/api/login")]
    [InlineData("GET", "/api/devices")]
    [InlineData("POST", "/api/devices")]
    [InlineData("DELETE", "/api/devices/1")]
    [InlineData("GET", "/api/devices/1/history")]
    [InlineData("GET", "/api/outages")]
    [InlineData("POST", "/api/results")]
    public async Task WithoutALogin_EverythingIsClosed(string method, string path)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(SomeDevice) };
        var response = await _api.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("rania", "wrong password")]
    [InlineData("someone", Password)]
    [InlineData("rania", "")]
    public async Task WrongLogin_IsRefused(string username, string password)
    {
        var client = _api.CreateClient();
        var response = await LogIn(client, username, password);

        Assert.False(response.IsSuccessStatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/devices")).StatusCode);
    }

    [Fact]
    public async Task RightLogin_CanUseTheDashboard_UntilLoggingOut()
    {
        var client = _api.CreateClient();
        var login = await LogIn(client);

        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        var cookie = Assert.Single(login.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);

        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/devices", SomeDevice)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/devices")).StatusCode);

        await client.DeleteAsync("/api/login");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/devices")).StatusCode);
    }

    [Fact]
    public async Task ChangingThePassword_LogsOutOldSessions()
    {
        var client = _api.CreateClient();
        await LogIn(client);
        UseDb(db => OwnerRules.SetPassword(db.Owners.Single(), "a different password"));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/devices")).StatusCode);
    }

    [Fact]
    public async Task Checker_CanOnlyReadDevicesAndSendResults()
    {
        UseDb(db => db.Devices.Add(new Device { Name = "Router", Target = "192.168.1.1" }));
        var checker = CreateChecker(_checkerKey);

        Assert.Equal(HttpStatusCode.OK, (await checker.GetAsync("/api/devices")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await checker.PostAsJsonAsync("/api/results", new { deviceId = 1, success = true, responseMs = 5 })).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await checker.PostAsJsonAsync("/api/devices", SomeDevice)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await checker.DeleteAsync("/api/devices/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await checker.GetAsync("/api/outages")).StatusCode);
    }

    [Fact]
    public async Task WrongCheckerKey_IsRefused()
    {
        var checker = CreateChecker("not the key");
        Assert.Equal(HttpStatusCode.Unauthorized, (await checker.GetAsync("/api/devices")).StatusCode);
    }

    [Fact]
    public async Task BrowserLogin_CannotFakeResults()
    {
        var client = _api.CreateClient();
        await LogIn(client);
        var response = await client.PostAsJsonAsync("/api/results", new { deviceId = 1, success = true });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TooManyTries_GetsBlocked_EvenWithTheRightPassword()
    {
        var client = _api.CreateClient();
        for (var i = 0; i < 10; i++)
            await LogIn(client, password: "guess number " + i);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await LogIn(client)).StatusCode);
    }
}
