using Microsoft.EntityFrameworkCore;
using SeatPulse.Domain;

namespace SeatPulse.Infrastructure.Persistence;

public sealed class SeatPulseDbContext(
    DbContextOptions<SeatPulseDbContext> options)
    : DbContext(options)
{
    public DbSet<SeatPulse.Domain.Event> Events => Set<SeatPulse.Domain.Event>();
    public DbSet<SeatPulse.Domain.Seat> Seats => Set<SeatPulse.Domain.Seat>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SeatPulse.Domain.Event>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.HasMany(x => x.Seats).WithOne(x => x.Event).HasForeignKey(x => x.EventId);
        });

        modelBuilder.Entity<SeatPulse.Domain.Seat>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SeatNumber).HasMaxLength(50).IsRequired();
            entity.HasIndex(x => new { x.EventId, x.SeatNumber }).IsUnique();
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.UserId).HasMaxLength(200).IsRequired();
            entity.HasIndex(x => new { x.EventId, x.SeatId }).IsUnique();
        });
    }
}