using Microsoft.EntityFrameworkCore;
using SmartFeeder.Domain.Entities;

namespace SmartFeeder.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Herd> Herds => Set<Herd>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<FeedEvent> FeedEvents => Set<FeedEvent>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.Property(x => x.Email).HasMaxLength(256).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
            e.Property(x => x.PasswordHash).IsRequired();
        });

        b.Entity<Herd>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Breed).HasMaxLength(100);
        });

        b.Entity<Device>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.ApiKeyHash).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.ApiKeyHash).IsUnique();
            e.HasOne(x => x.Herd)
             .WithMany(h => h.Devices)
             .HasForeignKey(x => x.HerdId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<FeedEvent>(e =>
        {
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(x => new { x.DeviceId, x.OccurredAt });
            e.HasOne(x => x.Device)
             .WithMany(d => d.Events)
             .HasForeignKey(x => x.DeviceId);
        });
    }
}
