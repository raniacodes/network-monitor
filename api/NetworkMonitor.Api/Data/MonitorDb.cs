using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Api.Models;

namespace NetworkMonitor.Api.Data;

public class MonitorDb(DbContextOptions<MonitorDb> options) : DbContext(options)
{
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<CheckResult> CheckResults => Set<CheckResult>();
    public DbSet<Outage> Outages => Set<Outage>();
    public DbSet<Owner> Owners => Set<Owner>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Device>(d =>
        {
            d.Property(x => x.Name).HasMaxLength(100);
            d.Property(x => x.Target).HasMaxLength(300);
            d.Property(x => x.CheckType).HasConversion<string>().HasMaxLength(20);
            d.Property(x => x.LastError).HasMaxLength(500);
        });

        model.Entity<CheckResult>(r =>
        {
            r.Property(x => x.Error).HasMaxLength(500);
            // This table gets big fast
            r.HasIndex(x => new { x.DeviceId, x.CheckedAt });
        });

        model.Entity<Outage>(o =>
        {
            o.Property(x => x.Reason).HasMaxLength(500);
            o.HasIndex(x => x.StartedAt);
            // A device can only have one outage going at a time
            o.HasIndex(x => x.DeviceId).IsUnique().HasFilter("[EndedAt] IS NULL");
        });

        model.Entity<Owner>(o =>
        {
            o.Property(x => x.Username).HasMaxLength(50);
            o.Property(x => x.PasswordHash).HasMaxLength(200);
            o.Property(x => x.CheckerKeyHash).HasMaxLength(64);
        });
    }
}
