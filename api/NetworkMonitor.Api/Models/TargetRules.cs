using System.Globalization;

namespace NetworkMonitor.Api.Models;

public static class TargetRules
{
    public static bool IsValid(string target, CheckType type) => type switch
    {
        CheckType.Http => IsWebAddress(target),
        CheckType.Tcp => IsHostAndPort(target),
        _ => IsHost(target)
    };

    private static bool IsWebAddress(string target) =>
        Uri.TryCreate(target, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    // This text ends up in the ping command, so don't let anything odd through.
    // Something like "-t" would make ping run forever.
    private static bool IsHost(string target) =>
        !target.StartsWith('-')
        && Uri.CheckHostName(target) is UriHostNameType.Dns or UriHostNameType.IPv4;

    // Looks like 192.168.1.10:1433
    private static bool IsHostAndPort(string target)
    {
        var parts = target.Split(':');
        return parts.Length == 2
               && IsHost(parts[0])
               && ushort.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var port)
               && port > 0;
    }
}
