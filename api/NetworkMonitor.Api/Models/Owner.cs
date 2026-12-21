namespace NetworkMonitor.Api.Models;

// There's only ever one of these, whoever runs the monitor
public class Owner
{
    public int Id { get; set; }
    public required string Username { get; set; }
    public string PasswordHash { get; set; } = "";
    public string CheckerKeyHash { get; set; } = "";

    // Changes with the password, which logs out every browser still using the old one
    public Guid SessionStamp { get; set; }
}
