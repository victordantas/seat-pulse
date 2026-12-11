using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SeatPulse.Infrastructure;
using SeatPulse.Infrastructure.Persistence;
using SeatPulse.Infrastructure.Hazelcast;
using SeatPulse.Application;
using SeatPulse.Domain;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

// Existing service registrations...
builder.Services
    .AddHealthChecks()
    .AddCheck(
        "self",
        () => HealthCheckResult.Healthy(),
        tags: ["live"]);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live")
});


app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.MapHealthChecks("/health");

app.MapGet("/api/events/{eventId:guid}/seats",
    async (Guid eventId, ISeatCatalog catalog, CancellationToken cancellationToken) =>
    {
        var seats = await catalog.GetSeatsAsync(eventId, cancellationToken);
        return Results.Ok(seats);
    })
    .WithName("GetEventSeats")
    .WithSummary("Gets the seats for an event.");

app.MapPost("/api/reservations",
    async (ReservationRequest request, SeatReservationService reservations,
        CancellationToken cancellationToken) =>
    {
        try
        {
            var ttl = request.TtlSeconds.HasValue
                ? TimeSpan.FromSeconds(request.TtlSeconds.Value)
                : (TimeSpan?)null;
            var hold = await reservations.ReserveAsync(
                request.EventId,
                request.SeatId,
                request.UserId,
                ttl,
                cancellationToken);
            return Results.Accepted($"/api/reservations/{hold.HoldId}", hold);
        }
        catch (KeyNotFoundException ex)
        {
            return Results.NotFound(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Results.Conflict(new { error = ex.Message });
        }
    })
    .WithName("ReserveSeat")
    .WithSummary("Temporarily reserves a seat.");

app.MapGet("/api/reservations/{eventId:guid}/{seatId:guid}",
    async (Guid eventId, Guid seatId, SeatReservationService reservations,
        CancellationToken cancellationToken) =>
    {
        var hold = await reservations.GetHoldAsync(eventId, seatId, cancellationToken);
        return hold is null
            ? Results.NotFound(new { error = "No active hold exists for this seat." })
            : Results.Ok(hold);
    })
    .WithName("GetSeatReservation");

app.MapDelete("/api/reservations/{eventId:guid}/{seatId:guid}/{holdId:guid}",
    async (Guid eventId, Guid seatId, Guid holdId,
        SeatReservationService reservations, CancellationToken cancellationToken) =>
    {
        var released = await reservations.ReleaseAsync(
            eventId, seatId, holdId, cancellationToken);
        return released
            ? Results.NoContent()
            : Results.NotFound(new { error = "Active hold was not found." });
    })
    .WithName("ReleaseSeatReservation");

app.MapGet("/debug/hazelcast", async (
    HazelcastClientHostedService hazelcast) =>
{
    var client = hazelcast.Client!;

    await using var map =
        await client.GetMapAsync<string, string>(
            "seatpulse-test-map");

    await map.PutAsync("message", "Hello Hazelcast!");

    var value = await map.GetAsync("message");

    return Results.Ok(new
    {
        Status = "Connected",
        Value = value
    });
});

app.MapGet("/debug/postgresql", async (
    SeatPulseDbContext dbContext) =>
{
    var connected = await dbContext.Database.CanConnectAsync();

    return Results.Ok(new
    {
        Status = connected ? "Connected" : "Disconnected"
    });
});

app.Run();

public sealed record ReservationRequest(
    Guid EventId,
    Guid SeatId,
    string UserId,
    int? TtlSeconds);

public partial class Program;