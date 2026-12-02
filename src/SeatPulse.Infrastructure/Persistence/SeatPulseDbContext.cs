using Microsoft.EntityFrameworkCore;

namespace SeatPulse.Infrastructure.Persistence;

public sealed class SeatPulseDbContext(
    DbContextOptions<SeatPulseDbContext> options)
    : DbContext(options)
{
}