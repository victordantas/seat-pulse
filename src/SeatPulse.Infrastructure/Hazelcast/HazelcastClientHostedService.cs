
using Hazelcast;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;

namespace SeatPulse.Infrastructure.Hazelcast;

public sealed class HazelcastClientHostedService(
    IConfiguration configuration) : IHostedService
{
    public IHazelcastClient? Client { get; private set; }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var address = configuration["Hazelcast:Address"]
            ?? "hazelcast:5701";

        var options = new HazelcastOptionsBuilder()
            .With(config =>
            {
                config.Networking.Addresses.Add(address);
            })
            .Build();

        Client = await HazelcastClientFactory
            .StartNewClientAsync(options);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (Client is not null)
        {
            await Client.DisposeAsync();
            Client = null;
        }
    }
}
