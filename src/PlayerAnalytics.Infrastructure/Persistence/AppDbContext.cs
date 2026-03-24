using Microsoft.EntityFrameworkCore;
using PlayerAnalytics.Domain.Entities;

namespace PlayerAnalytics.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Player> Players => Set<Player>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<SpinEvent> SpinEvents => Set<SpinEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Player>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Username).IsRequired().HasMaxLength(100);
            e.Property(p => p.Email).IsRequired().HasMaxLength(255);
            e.HasIndex(p => p.Email).IsUnique();
            e.HasMany(p => p.Sessions).WithOne(s => s.Player).HasForeignKey(s => s.PlayerId);
        });

        modelBuilder.Entity<Session>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.GameId).IsRequired().HasMaxLength(100);
            e.Ignore(s => s.NetResult);
            e.Ignore(s => s.Duration);
            e.HasMany(s => s.SpinEvents).WithOne(se => se.Session).HasForeignKey(se => se.SessionId);
        });

        modelBuilder.Entity<SpinEvent>(e =>
        {
            e.HasKey(se => se.Id);
        });
    }
}
