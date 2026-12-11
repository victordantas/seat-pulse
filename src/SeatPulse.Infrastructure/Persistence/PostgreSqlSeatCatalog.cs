using Microsoft.EntityFrameworkCore;
using SeatPulse.Application;
using SeatPulse.Domain;

namespace SeatPulse.Infrastructure.Persistence;

public sealed class PostgreSqlSeatCatalog(SeatPulseDbContext dbContext) : ISeatCatalog
{
    public async Task<bool> SeatExistsAsync(Guid eventId, Guid seatId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Seats.AnyAsync(
            x => x.EventId == eventId && x.Id == seatId,
            cancellationToken);

    public async Task<bool> SeatIsAvailableAsync(Guid eventId, Guid seatId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Seats.AnyAsync(
            x => x.EventId == eventId &&
                 x.Id == seatId &&
                 x.Status == SeatStatus.Available,
            cancellationToken);

    public async Task MarkHeldAsync(Guid eventId, Guid seatId,
        CancellationToken cancellationToken = default)
    {
        var seat = await RequiredSeatAsync(eventId, seatId, cancellationToken);
        seat.Status = SeatStatus.Held;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAvailableAsync(Guid eventId, Guid seatId,
        CancellationToken cancellationToken = default)
    {
        var seat = await RequiredSeatAsync(eventId, seatId, cancellationToken);
        seat.Status = SeatStatus.Available;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<Seat>> GetSeatsAsync(Guid eventId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Seats
            .AsNoTracking()
            .Where(x => x.EventId == eventId)
            .OrderBy(x => x.SeatNumber)
            .ToListAsync(cancellationToken);

    private async Task<Seat> RequiredSeatAsync(
        Guid eventId,
        Guid seatId,
        CancellationToken cancellationToken)
    {
        return await dbContext.Seats.SingleAsync(
            x => x.EventId == eventId && x.Id == seatId,
            cancellationToken);
    }
}
