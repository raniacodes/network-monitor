using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Api.Alerts;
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

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();
