using System;
using System.Net.Sockets;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Infrastructure.Data.BlobStorage;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Infrastructure.Data.BlobStorage.IntegrationTests;

/// <summary>
/// Checks once whether Azurite answers. Tests call <see cref="RequireAzurite"/> to skip fast
/// (or to fail, when AZURITE_REQUIRED=true, so CI never skips silently).
/// </summary>
public sealed class AzuriteFixture : IAsyncLifetime
{
    public const string ConnectionString = "UseDevelopmentStorage=true";

    // The host and port can be overridden to prove the skip path (for example, a closed port).
    private static string Host => Environment.GetEnvironmentVariable("AZURITE_HOST") ?? "127.0.0.1";

    private static int Port =>
        int.TryParse(Environment.GetEnvironmentVariable("AZURITE_BLOB_PORT"), out var port) ? port : 10000;

    private static bool Required =>
        string.Equals(Environment.GetEnvironmentVariable("AZURITE_REQUIRED"), "true", StringComparison.OrdinalIgnoreCase);

    public bool Available { get; private set; }

    public async ValueTask InitializeAsync()
    {
        try
        {
            using var client = new TcpClient();
            using var timeout = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(2));
            await client.ConnectAsync(Host, Port, timeout.Token);
            Available = true;
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException)
        {
            Available = false;
        }
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public void RequireAzurite()
    {
        if (Available)
            return;

        var reason = $"Azurite does not answer on {Host}:{Port}. Start it with './dev azurite' or 'docker run -p 10000-10002:10000-10002 mcr.microsoft.com/azure-storage/azurite'.";

        if (Required)
            Assert.Fail("AZURITE_REQUIRED=true, but " + reason);

        Assert.Skip(reason);
    }

    public BlobServiceClient CreateServiceClient() => new(ConnectionString);

    public BlobStorageRepository CreateRepository(string container) =>
        new(
            Options.Create(new Settings { ConnectionString = ConnectionString, Container = container }),
            NullLogger<BlobStorageRepository>.Instance);
}
