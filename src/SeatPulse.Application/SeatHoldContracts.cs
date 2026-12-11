using SeatPulse.Domain;

namespace SeatPulse.Application;

public interface ISeatHoldStore
{
    Task<SeatHold?> AcquireAsync(Guid eventId, Guid seatId, string userId,
        TimeSpan ttl, CancellationToken cancellationToken = default);

    Task<SeatHold?> GetAsync(Guid eventId, Guid seatId,
        CancellationToken cancellationToken = default);

    Task<bool> ReleaseAsync(Guid eventId, Guid seatId, Guid holdId,
        CancellationToken cancellationToken = default);
}

public interface ISeatCatalog
{
    Task<bool> SeatExistsAsync(Guid eventId, Guid seatId,
        CancellationToken cancellationToken = default);
    Task<bool> SeatIsAvailableAsync(Guid eventId, Guid seatId,
        CancellationToken cancellationToken = default);
    Task MarkHeldAsync(Guid eventId, Guid seatId,
        CancellationToken cancellationToken = default);
    Task MarkAvailableAsync(Guid eventId, Guid seatId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<Seat>> GetSeatsAsync(Guid eventId,
        CancellationToken cancellationToken = default);
}

public sealed class SeatReservationService(
    ISeatHoldStore holds,
    ISeatCatalog catalog)
{
    public async Task<SeatHold> ReserveAsync(
        Guid eventId,
        Guid seatId,
        string userId,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        var effectiveTtl = ttl ?? TimeSpan.FromMinutes(10);
        if (effectiveTtl <= TimeSpan.Zero || effectiveTtl > TimeSpan.FromHours(24))
            throw new ArgumentOutOfRangeException(nameof(ttl),
                "Reservation TTL must be greater than zero and at most 24 hours.");

        if (!await catalog.SeatExistsAsync(eventId, seatId, cancellationToken))
            throw new KeyNotFoundException("The requested seat does not exist.");

        if (!await catalog.SeatIsAvailableAsync(eventId, seatId, cancellationToken))
            throw new InvalidOperationException("The requested seat is not available.");

        var hold = await holds.AcquireAsync(
            eventId, seatId, userId, effectiveTtl, cancellationToken);

        if (hold is null)
            throw new InvalidOperationException("The requested seat is already held.");

        await catalog.MarkHeldAsync(eventId, seatId, cancellationToken);
        return hold;
    }

    public Task<SeatHold?> GetHoldAsync(Guid eventId, Guid seatId,
        CancellationToken cancellationToken = default) =>
        holds.GetAsync(eventId, seatId, cancellationToken);

    public async Task<bool> ReleaseAsync(Guid eventId, Guid seatId, Guid holdId,
        CancellationToken cancellationToken = default)
    {
        if (!await holds.ReleaseAsync(eventId, seatId, holdId, cancellationToken))
            return false;

        await catalog.MarkAvailableAsync(eventId, seatId, cancellationToken);
        return true;
    }
}
