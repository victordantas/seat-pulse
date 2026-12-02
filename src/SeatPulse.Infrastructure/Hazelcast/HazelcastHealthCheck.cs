using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace SeatPulse.Infrastructure.Hazelcast;

public sealed class HazelcastHealthCheck(
    HazelcastClientHostedService hazelcast)
    : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (hazelcast.Client is null)
            {
                return HealthCheckResult.Unhealthy(
                    "Hazelcast client is not initialized.");
            }

            await using var map =
                await hazelcast.Client.GetMapAsync<string, string>(
                    "seatpulse-health-check");

            await map.GetAsync("health");

            return HealthCheckResult.Healthy(
                "Hazelcast connection is operational.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "Hazelcast connection failed.",
                ex);
        }
    }
}