using SeatPulse.Application;
using SeatPulse.Domain;

namespace SeatPulse.UnitTests;

public sealed class SeatReservationServiceTests
{
    private readonly Guid _eventId = Guid.NewGuid();
    private readonly Guid _seatId = Guid.NewGuid();

    [Fact]
    public async Task ReserveAsync_CreatesHold_WhenSeatIsAvailable()
    {
        var catalog = new FakeSeatCatalog(_eventId, _seatId);
        var holds = new InMemorySeatHoldStore();
        var service = new SeatReservationService(holds, catalog);

        var hold = await service.ReserveAsync(
            _eventId, _seatId, "user-1", TimeSpan.FromMinutes(5));

        Assert.Equal(_eventId, hold.EventId);
        Assert.Equal(_seatId, hold.SeatId);
        Assert.Equal("user-1", hold.UserId);
        Assert.Equal(SeatStatus.Held, catalog.Seats[_seatId].Status);
    }

    [Fact]
    public async Task ReserveAsync_RejectsSecondConcurrentHold()
    {
        var catalog = new FakeSeatCatalog(_eventId, _seatId);
        var holds = new InMemorySeatHoldStore();
        var service = new SeatReservationService(holds, catalog);

        await service.ReserveAsync(_eventId, _seatId, "user-1");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ReserveAsync(_eventId, _seatId, "user-2"));
    }

    [Fact]
    public async Task ReleaseAsync_MakesSeatAvailable_WhenHoldIdMatches()
    {
        var catalog = new FakeSeatCatalog(_eventId, _seatId);
        var holds = new InMemorySeatHoldStore();
        var service = new SeatReservationService(holds, catalog);
        var hold = await service.ReserveAsync(_eventId, _seatId, "user-1");

        Assert.True(await service.ReleaseAsync(_eventId, _seatId, hold.HoldId));
        Assert.Equal(SeatStatus.Available, catalog.Seats[_seatId].Status);
        Assert.Null(await service.GetHoldAsync(_eventId, _seatId));
    }

    [Fact]
    public async Task ReleaseAsync_DoesNotReleaseSeat_WhenHoldIdIsWrong()
    {
        var catalog = new FakeSeatCatalog(_eventId, _seatId);
        var holds = new InMemorySeatHoldStore();
        var service = new SeatReservationService(holds, catalog);
        await service.ReserveAsync(_eventId, _seatId, "user-1");

        Assert.False(await service.ReleaseAsync(_eventId, _seatId, Guid.NewGuid()));
        Assert.Equal(SeatStatus.Held, catalog.Seats[_seatId].Status);
    }

    [Fact]
    public async Task ReserveAsync_Throws_WhenSeatDoesNotExist()
    {
        var catalog = new FakeSeatCatalog(_eventId, _seatId);
        var service = new SeatReservationService(
            new InMemorySeatHoldStore(), catalog);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.ReserveAsync(_eventId, Guid.NewGuid(), "user-1"));
    }

    [Fact]
    public async Task ReserveAsync_RejectsInvalidTtl()
    {
        var catalog = new FakeSeatCatalog(_eventId, _seatId);
        var service = new SeatReservationService(
            new InMemorySeatHoldStore(), catalog);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.ReserveAsync(_eventId, _seatId, "user-1", TimeSpan.Zero));
    }

    [Fact]
    public async Task ConcurrentReservations_ReturnOnlyOneSuccessfulHold()
    {
        var catalog = new FakeSeatCatalog(_eventId, _seatId);
        var holds = new InMemorySeatHoldStore();
        var service = new SeatReservationService(holds, catalog);

        var results = await Task.WhenAll(
            Enumerable.Range(1, 50).Select(async index =>
            {
                try
                {
                    await service.ReserveAsync(
                        _eventId, _seatId, $"user-{index}",
                        TimeSpan.FromMinutes(5));
                    return true;
                }
                catch (InvalidOperationException)
                {
                    return false;
                }
            }));

        Assert.Equal(1, results.Count(x => x));
    }

    [Fact]
    public async Task ExpiredHold_IsNoLongerReturned()
    {
        var holds = new InMemorySeatHoldStore();
        await holds.AcquireAsync(
            _eventId, _seatId, "user-1", TimeSpan.FromMilliseconds(20));

        await Task.Delay(40);

        Assert.Null(await holds.GetAsync(_eventId, _seatId));
    }

    private sealed class FakeSeatCatalog(
        Guid eventId,
        Guid seatId) : ISeatCatalog
    {
        public Dictionary<Guid, Seat> Seats { get; } = new()
        {
            [seatId] = new Seat
            {
                Id = seatId,
                EventId = eventId,
                SeatNumber = "A1",
                Status = SeatStatus.Available
            }
        };

        public Task<bool> SeatExistsAsync(Guid eventId, Guid seatId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Seats.TryGetValue(seatId, out var seat) &&
                            seat.EventId == eventId);

        public Task<bool> SeatIsAvailableAsync(Guid eventId, Guid seatId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Seats.TryGetValue(seatId, out var seat) &&
                            seat.EventId == eventId &&
                            seat.Status == SeatStatus.Available);

        public Task MarkHeldAsync(Guid eventId, Guid seatId,
            CancellationToken cancellationToken = default)
        {
            Seats[seatId].Status = SeatStatus.Held;
            return Task.CompletedTask;
        }

        public Task MarkAvailableAsync(Guid eventId, Guid seatId,
            CancellationToken cancellationToken = default)
        {
            Seats[seatId].Status = SeatStatus.Available;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyCollection<Seat>> GetSeatsAsync(Guid eventId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<Seat>>(Seats.Values.ToList());
    }
}
