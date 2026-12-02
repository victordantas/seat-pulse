using System.Net;
using System.Net.Sockets;
using Hazelcast;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;

namespace SeatPulse.Infrastructure.Hazelcast;

public sealed class HazelcastClientHostedService(
    IConfiguration configuration) : IHostedService
{
    public IHazelcastClient? Client { get; private set; }

    /// <summary>
    /// Starts the Hazelcast client.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Starting Hazelcast client...");

        var address = configuration["Hazelcast:Address"];
        if (string.IsNullOrWhiteSpace(address))
        {
            address = "localhost:5701";
        }

        address = address.Trim();

        var options = new HazelcastOptionsBuilder()
            .With(config =>
            {
                config.Networking.Addresses.Add(address);
                //config.Networking.Addresses.Add("172.18.0.2:5701");
                Console.WriteLine(
                    $"Hazelcast addresses: {string.Join(", ", config.Networking.Addresses)}");

                config.Networking.Ssl.Enabled = false;

                // Fail instead of retrying indefinitely.
                config.Networking.ConnectionRetry
                    .ClusterConnectionTimeoutMilliseconds = 15000;
            })
            .Build();

        //Client = await HazelcastClientFactory
        //    .StartNewClientAsync(options, cancellationToken);

        Client = await HazelcastClientFactory.StartNewClientAsync(options, cancellationToken);

        Console.WriteLine("Hazelcast client started.");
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
