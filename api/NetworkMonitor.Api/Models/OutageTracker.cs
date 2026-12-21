namespace NetworkMonitor.Api.Models;

public static class OutageTracker
{
    // Updates the device with its newest check. Returns an outage if one just started.
    public static Outage? Apply(Device device, Outage? openOutage, CheckResult result)
    {
        var gapInChecks = device.LastCheckedAt is null
                          || result.CheckedAt - device.LastCheckedAt > StatusRules.StaleAfter;

        device.LastCheckedAt = result.CheckedAt;
        device.LastResponseMs = result.ResponseMs;
        device.LastError = result.Success ? null : result.Error;

        if (result.Success)
        {
            device.FailuresInARow = 0;
            device.FailingSince = null;
            if (openOutage is not null)
                openOutage.EndedAt = result.CheckedAt;
            return null;
        }

        // If the checker was off for a while, we don't know what happened in between.
        // Start counting again instead of blaming the device for the whole gap.
        if (gapInChecks && openOutage is null)
        {
            device.FailuresInARow = 0;
            device.FailingSince = null;
        }

        device.FailuresInARow++;
        device.FailingSince ??= result.CheckedAt;

        if (openOutage is not null || device.FailuresInARow < StatusRules.FailuresBeforeDown)
            return null;

        return new Outage
        {
            DeviceId = device.Id,
            // It broke at the first miss, not the third
            StartedAt = device.FailingSince.Value,
            Reason = result.Error
        };
    }
}
