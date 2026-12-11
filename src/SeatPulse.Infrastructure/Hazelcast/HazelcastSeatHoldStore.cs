using Hazelcast.DistributedObjects;
using SeatPulse.Application;
using SeatPulse.Domain;

namespace SeatPulse.Infrastructure.Hazelcast;

public sealed class HazelcastSeatHoldStore(
    HazelcastClientHostedService clientService) : ISeatHoldStore
{
    private const string MapName = "seatpulse-seat-holds";

    public async Task<SeatHold?> AcquireAsync(
        Guid eventId,
        Guid seatId,
        string userId,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        var client = clientService.Client
            ?? throw new InvalidOperationException("Hazelcast client is not initialized.");
        await using var map = await client.GetMapAsync<string, SeatHold>(MapName);
        var key = HoldKey(eventId, seatId);
        var hold = new SeatHold(eventId, seatId, userId, Guid.NewGuid(),
            DateTimeOffset.UtcNow.Add(ttl));
        var existing = await map.PutIfAbsentAsync(key, hold, ttl);
        return existing is null ? hold : null;
    }

    public async Task<SeatHold?> GetAsync(
        Guid eventId,
        Guid seatId,
        CancellationToken cancellationToken = default)
    {
        var client = clientService.Client
            ?? throw new InvalidOperationException("Hazelcast client is not initialized.");
        await using var map = await client.GetMapAsync<string, SeatHold>(MapName);
        return await map.GetAsync(HoldKey(eventId, seatId));
    }

    public async Task<bool> ReleaseAsync(
        Guid eventId,
        Guid seatId,
        Guid holdId,
        CancellationToken cancellationToken = default)
    {
        var client = clientService.Client
            ?? throw new InvalidOperationException("Hazelcast client is not initialized.");
        await using var map = await client.GetMapAsync<string, SeatHold>(MapName);
        var hold = await map.GetAsync(HoldKey(eventId, seatId));
        if (hold is null || hold.HoldId != holdId)
            return false;
        return await map.RemoveAsync(HoldKey(eventId, seatId), hold);
    }

    private static string HoldKey(Guid eventId, Guid seatId) =>
        $"{eventId:N}:{seatId:N}";
}
