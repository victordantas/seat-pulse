using System.Collections.Concurrent;
using SeatPulse.Domain;

namespace SeatPulse.Application;

public sealed class InMemorySeatHoldStore : ISeatHoldStore
{
    private readonly ConcurrentDictionary<(Guid EventId, Guid SeatId), SeatHold> _holds = new();

    public Task<SeatHold?> AcquireAsync(Guid eventId, Guid seatId, string userId,
        TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        var key = (eventId, seatId);
        while (_holds.TryGetValue(key, out var existing))
        {
            if (existing.ExpiresAtUtc > DateTimeOffset.UtcNow)
                return Task.FromResult<SeatHold?>(null);
            _holds.TryRemove(key, out _);
        }

        var hold = new SeatHold(eventId, seatId, userId, Guid.NewGuid(),
            DateTimeOffset.UtcNow.Add(ttl));
        return Task.FromResult<SeatHold?>(
            _holds.TryAdd(key, hold) ? hold : null);
    }

    public Task<SeatHold?> GetAsync(Guid eventId, Guid seatId,
        CancellationToken cancellationToken = default)
    {
        var key = (eventId, seatId);
        if (_holds.TryGetValue(key, out var hold) &&
            hold.ExpiresAtUtc <= DateTimeOffset.UtcNow)
        {
            _holds.TryRemove(key, out _);
            return Task.FromResult<SeatHold?>(null);
        }

        return Task.FromResult(hold);
    }

    public Task<bool> ReleaseAsync(Guid eventId, Guid seatId, Guid holdId,
        CancellationToken cancellationToken = default)
    {
        var key = (eventId, seatId);
        if (_holds.TryGetValue(key, out var hold) && hold.HoldId == holdId)
            return Task.FromResult(_holds.TryRemove(key, out _));
        return Task.FromResult(false);
    }
}
