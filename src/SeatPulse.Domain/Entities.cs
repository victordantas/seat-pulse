namespace SeatPulse.Domain;

public sealed class Event
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset StartsAtUtc { get; set; }
    public ICollection<Seat> Seats { get; set; } = [];
}

public sealed class Seat
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public string SeatNumber { get; set; } = string.Empty;
    public SeatStatus Status { get; set; } = SeatStatus.Available;
    public Event? Event { get; set; }
}

public enum SeatStatus
{
    Available,
    Held,
    Confirmed
}

public sealed class Booking
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public Guid SeatId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? ConfirmedAtUtc { get; set; }
}

public enum BookingStatus
{
    Pending,
    Confirmed,
    Cancelled
}
