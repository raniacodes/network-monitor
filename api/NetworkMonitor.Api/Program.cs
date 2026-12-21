using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Api.Alerts;
using NetworkMonitor.Api.Auth;
using NetworkMonitor.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    // So the JSON says "Up" instead of 1
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddDbContext<MonitorDb>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("MonitorDb")));

builder.Services.AddHttpClient<DiscordAlerts>(http => http.Timeout = TimeSpan.FromSeconds(5))
    // The default logging prints the full link to the console
    .RemoveAllLoggers();

builder.Services.AddLogin();

// Login cookies are signed with these keys. Docker throws them away on every restart
// unless they're kept in a volume, which would log everyone out.
if (builder.Configuration["KeysFolder"] is { } keysFolder)
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysFolder));

builder.Services.AddOpenApi();

var app = builder.Build();

// Docker starts with an empty database, so there's nobody to run the migrations by hand
if (app.Configuration.GetValue<bool>("MigrateOnStart"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<MonitorDb>().Database.MigrateAsync();
}

if (args is ["setup"])
{
    await SetupCommand.RunAsync(app);
    return;
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

app.Run();
