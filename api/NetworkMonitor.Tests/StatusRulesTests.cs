using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Tests;

public class StatusRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, DeviceStatus.Up)]
    [InlineData(1, DeviceStatus.Failing)]
    [InlineData(2, DeviceStatus.Failing)]
    [InlineData(3, DeviceStatus.Down)]
    [InlineData(50, DeviceStatus.Down)]
    public void Status_DependsOnFailuresInARow(int failures, DeviceStatus expected)
    {
        Assert.Equal(expected, StatusRules.GetStatus(failures, Now.AddSeconds(-10), Now));
    }

    [Fact]
    public void NeverChecked_IsUnknown()
    {
        Assert.Equal(DeviceStatus.Unknown, StatusRules.GetStatus(0, null, Now));
    }

    [Fact]
    public void OldResult_IsUnknown_EvenIfItWasUp()
    {
        Assert.Equal(DeviceStatus.Unknown, StatusRules.GetStatus(0, Now.AddMinutes(-3), Now));
    }

    [Theory]
    [InlineData("192.168.1.1", CheckType.Ping, true)]
    [InlineData("router.local", CheckType.Ping, true)]
    [InlineData("-t", CheckType.Ping, false)]
    [InlineData("8.8.8.8 & del", CheckType.Ping, false)]
    [InlineData("https://example.com", CheckType.Http, true)]
    [InlineData("example.com", CheckType.Http, false)]
    [InlineData("file:///c:/secret.txt", CheckType.Http, false)]
    [InlineData("192.168.1.10:1433", CheckType.Tcp, true)]
    [InlineData("localhost:5080", CheckType.Tcp, true)]
    [InlineData("192.168.1.10", CheckType.Tcp, false)]
    [InlineData("192.168.1.10:0", CheckType.Tcp, false)]
    [InlineData("192.168.1.10:70000", CheckType.Tcp, false)]
    [InlineData("-t:1433", CheckType.Tcp, false)]
    public void Target_MustMatchTheCheckType(string target, CheckType type, bool expected)
    {
        Assert.Equal(expected, TargetRules.IsValid(target, type));
    }
}
