namespace SeatPulse.Domain;

public sealed record SeatHold(
    Guid EventId,
    Guid SeatId,
    string UserId,
    Guid HoldId,
    DateTimeOffset ExpiresAtUtc);
