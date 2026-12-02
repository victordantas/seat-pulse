using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SeatPulse.Infrastructure.Hazelcast;
using SeatPulse.Infrastructure.Persistence;


namespace SeatPulse.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<HazelcastClientHostedService>();

        services.AddSingleton<IHostedService>(sp =>
            sp.GetRequiredService<HazelcastClientHostedService>());

        var connectionString =
            configuration.GetConnectionString("PostgreSQL")
            ?? throw new InvalidOperationException(
                "PostgreSQL connection string is missing.");

        services.AddDbContext<SeatPulseDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddHealthChecks()
            .AddCheck<HazelcastHealthCheck>(
                "hazelcast",
                tags: ["ready"])
            .AddCheck<PostgreSqlHealthCheck>(
                "postgresql",
                tags: ["ready"]);

        return services;
    }
}