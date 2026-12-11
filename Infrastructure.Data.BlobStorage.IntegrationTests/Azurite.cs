using System;
using System.Net.Sockets;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace Infrastructure.Data.BlobStorage.IntegrationTests;

/// <summary>
/// Checks once whether Azurite answers. Tests call <see cref="RequireAzurite"/> to skip fast
/// (or to fail, when AZURITE_REQUIRED=true, so CI never skips silently).
/// </summary>
public static class Azurite
{
    public const string ConnectionString = "UseDevelopmentStorage=true";

    // The host and port can be overridden to prove the skip path (for example, a closed port).
    private static string Host => Environment.GetEnvironmentVariable("AZURITE_HOST") ?? "127.0.0.1";

    private static int Port =>
        int.TryParse(Environment.GetEnvironmentVariable("AZURITE_BLOB_PORT"), out var port) ? port : 10000;

    private static bool Required =>
        string.Equals(Environment.GetEnvironmentVariable("AZURITE_REQUIRED"), "true", StringComparison.OrdinalIgnoreCase);

    private static readonly Lazy<bool> available = new(Probe);

    public static bool Available => available.Value;

    private static bool Probe()
    {
        try
        {
            using var client = new TcpClient();
            return client.ConnectAsync(Host, Port).Wait(TimeSpan.FromSeconds(2)) && client.Connected;
        }
        catch (Exception ex) when (ex is SocketException or AggregateException)
        {
            return false;
        }
    }

    public static void RequireAzurite()
    {
        if (Available)
            return;

        var reason = $"Azurite does not answer on {Host}:{Port}. Start it with './dev azurite' or 'docker run -p 10000-10002:10000-10002 mcr.microsoft.com/azure-storage/azurite'.";

        if (Required)
            Assert.Fail("AZURITE_REQUIRED=true, but " + reason);

        Assert.Ignore(reason);
    }

    public static BlobServiceClient CreateServiceClient() => new(ConnectionString);

    public static BlobStorageRepository CreateRepository(string container) =>
        new(
            Options.Create(new Settings { ConnectionString = ConnectionString, Container = container }),
            NullLogger<BlobStorageRepository>.Instance);
}
