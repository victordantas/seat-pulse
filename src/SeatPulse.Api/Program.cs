using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SeatPulse.Infrastructure;
using SeatPulse.Infrastructure.Persistence;
using SeatPulse.Infrastructure.Hazelcast;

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