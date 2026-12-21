using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Api.Data;
using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Api.Auth;

// Runs with "dotnet run -- setup". It's a command and not a page on the site
// so nobody else can get there first and pick the password.
public static class SetupCommand
{
    public static async Task RunAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MonitorDb>();
        var owner = await db.Owners.SingleOrDefaultAsync();

        Console.WriteLine(owner is null ? "Pick a login for the monitor." : "This replaces your current login.");
        var username = Ask("Username: ", hide: false).Trim();
        if (username.Length is 0 or > 50)
        {
            Stop("The username needs to be 1 to 50 characters.");
            return;
        }

        var password = Ask($"Password (at least {OwnerRules.MinPasswordLength} characters, it won't show): ", hide: true);
        if (password.Length < OwnerRules.MinPasswordLength)
        {
            Stop("That password is too short.");
            return;
        }
        if (Ask("Same password again: ", hide: true) != password)
        {
            Stop("Those didn't match.");
            return;
        }

        if (owner is null)
        {
            owner = new Owner { Username = username };
            db.Owners.Add(owner);
        }
        owner.Username = username;
        OwnerRules.SetPassword(owner, password);
        var key = OwnerRules.SetNewCheckerKey(owner);

        var keyFile = Path.GetFullPath(
            app.Configuration["CheckerKeyFile"] ?? "../../checker/key.txt", app.Environment.ContentRootPath);
        await File.WriteAllTextAsync(keyFile, key);
        await db.SaveChangesAsync();

        Console.WriteLine($"Done. The checker's new key is in {keyFile}");
    }

    private static void Stop(string reason)
    {
        Console.WriteLine($"{reason} Nothing was changed.");
        Environment.ExitCode = 1;
    }

    private static string Ask(string question, bool hide)
    {
        Console.Write(question);
        if (!hide || Console.IsInputRedirected)
            return Console.ReadLine() ?? "";

        var typed = "";
        while (Console.ReadKey(intercept: true) is var key && key.Key != ConsoleKey.Enter)
        {
            if (key.Key == ConsoleKey.Backspace)
                typed = typed.Length > 0 ? typed[..^1] : "";
            else if (!char.IsControl(key.KeyChar))
                typed += key.KeyChar;
        }
        Console.WriteLine();
        return typed;
    }
}
