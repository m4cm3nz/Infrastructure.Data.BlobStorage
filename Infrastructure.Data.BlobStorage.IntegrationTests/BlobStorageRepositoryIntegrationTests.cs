using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Azure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace Infrastructure.Data.BlobStorage.IntegrationTests;

public class Item
{
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
}

public class BlobStorageRepositoryIntegrationTests
{
    // One container per test (new instance per test), so tests never share state and can run in parallel.
    private readonly string container = "it-" + Guid.NewGuid().ToString("N");

    [SetUp]
    public void SetUp() => Azurite.RequireAzurite();

    [TearDown]
    public async Task TearDown()
    {
        if (Azurite.Available)
            await Azurite.CreateServiceClient().GetBlobContainerClient(container).DeleteIfExistsAsync();
    }

    [Test]
    public async Task Upload_CreatesContainerAutomatically()
    {
        var containerClient = Azurite.CreateServiceClient().GetBlobContainerClient(container);
        Assert.That((await containerClient.ExistsAsync()).Value, Is.False);

        await Azurite.CreateRepository(container).Upload("hello", "a.txt");

        Assert.That((await containerClient.ExistsAsync()).Value, Is.True);
    }

    [Test]
    public async Task Upload_String_StoresUtf8Text()
    {
        var repository = Azurite.CreateRepository(container);

        await repository.Upload("Serviço remoto", "text.txt");

        var content = await repository.DownloadContent("text.txt");
        Assert.That(content, Is.Not.Null);
        Assert.That(content!.ToString(), Is.EqualTo("Serviço remoto"));
    }

    [Test]
    public async Task Upload_String_StoresExactUtf8BytesWithoutBom()
    {
        var repository = Azurite.CreateRepository(container);

        await repository.Upload("Serviço remoto", "bytes.txt");

        var content = await repository.DownloadContent("bytes.txt");
        var expected = new byte[]
        {
            0x53, 0x65, 0x72, 0x76, 0x69, 0xC3, 0xA7, 0x6F, 0x20, 0x72, 0x65, 0x6D, 0x6F, 0x74, 0x6F
        };
        Assert.That(content.ToArray(), Is.EqualTo(expected));
    }

    [Test]
    public async Task Upload_Object_StoresExactJsonBytes()
    {
        var repository = Azurite.CreateRepository(container);

        await repository.Upload(new Item { Name = "Serviço", Quantity = 3 }, "bytes.json");

        var content = await repository.DownloadContent("bytes.json");
        // Indented, camelCase, no BOM, non-ASCII written as UTF-8 (not escaped), no trailing newline.
        var expected = Encoding.UTF8.GetBytes("{\n  \"name\": \"Serviço\",\n  \"quantity\": 3\n}");
        Assert.That(content.ToArray(), Is.EqualTo(expected));
    }

    [Test]
    public async Task Upload_Object_StoresCamelCaseJson()
    {
        var repository = Azurite.CreateRepository(container);

        await repository.Upload(new Item { Name = "Serviço", Quantity = 3 }, "item.json");

        var content = await repository.DownloadContent("item.json");
        Assert.That(content, Is.Not.Null);
        var json = content!.ToString();
        Assert.That(json, Does.Contain("\"name\": \"Serviço\""));
        Assert.That(json, Does.Contain("\"quantity\": 3"));
    }

    [Test]
    public async Task Upload_SameNameTwice_Overwrites()
    {
        var repository = Azurite.CreateRepository(container);

        await repository.Upload("first", "same.txt");
        await repository.Upload("second", "same.txt");

        Assert.That((await repository.DownloadContent("same.txt"))?.ToString(), Is.EqualTo("second"));
    }

    [Test]
    public async Task Download_ReturnsStreamWithContent()
    {
        var repository = Azurite.CreateRepository(container);
        await repository.Upload("stream content", "s.txt");

        using var stream = await repository.Download("s.txt");

        Assert.That(stream, Is.Not.Null);
        using var reader = new StreamReader(stream!, Encoding.UTF8);
        Assert.That(await reader.ReadToEndAsync(), Is.EqualTo("stream content"));
    }

    [Test]
    public async Task DownloadContent_ReturnsBinaryDataWithContent()
    {
        var repository = Azurite.CreateRepository(container);
        await repository.Upload("binary content", "b.txt");

        var content = await repository.DownloadContent("b.txt");

        Assert.That(content, Is.Not.Null);
        Assert.That(content!.ToString(), Is.EqualTo("binary content"));
    }

    [Test]
    public async Task Exists_IsTrueForUploadedBlobAndFalseForOthers()
    {
        var repository = Azurite.CreateRepository(container);
        await repository.Upload("x", "present.txt");

        Assert.That(repository.Exists("present.txt"), Is.True);
        Assert.That(repository.Exists("absent.txt"), Is.False);
    }

    [Test]
    public async Task ExistsAsync_IsTrueForUploadedBlobAndFalseForOthers()
    {
        var repository = Azurite.CreateRepository(container);
        await repository.Upload("x", "present.txt");

        Assert.That(await repository.ExistsAsync("present.txt"), Is.True);
        Assert.That(await repository.ExistsAsync("absent.txt"), Is.False);
    }

    [Test]
    public async Task Exists_And_ExistsAsync_MissingContainer_AreFalse()
    {
        var repository = Azurite.CreateRepository(container);

        Assert.That(repository.Exists("any.txt"), Is.False);
        Assert.That(await repository.ExistsAsync("any.txt"), Is.False);
    }

    [Test]
    public async Task Upload_ConcurrentToNewContainer_AllSucceed()
    {
        var repository = Azurite.CreateRepository(container);

        await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(i => repository.Upload("content " + i, $"file-{i}.txt")));

        for (var i = 0; i < 10; i++)
            Assert.That(repository.Exists($"file-{i}.txt"), Is.True);
    }

    [Test]
    public async Task Download_MissingBlob_ReturnsNull()
    {
        var repository = Azurite.CreateRepository(container);
        await repository.Upload("x", "present.txt");

        Assert.That(await repository.Download("missing.txt"), Is.Null);
    }

    [Test]
    public async Task DownloadContent_MissingBlob_ReturnsNull()
    {
        var repository = Azurite.CreateRepository(container);
        await repository.Upload("x", "present.txt");

        Assert.That(await repository.DownloadContent("missing.txt"), Is.Null);
    }

    [Test]
    public async Task Upload_WhenStorageFails_ReturnsFaultedTask()
    {
        // A storage failure surfaces through the returned Task.
        var repository = UnreachableRepository();

        await Assert.CatchAsync<Exception>(() => repository.Upload("x", "a.txt"));
    }

    [Test]
    public async Task Download_WhenStorageFails_Throws()
    {
        // With the opt-in setting, only a missing blob returns null; other failures throw (#8).
        var repository = Repository(throwOnDownloadError: true, wrongKey: true);

        await Assert.CatchAsync<RequestFailedException>(() => repository.Download("a.txt"));
    }

    [Test]
    public async Task DownloadContent_WhenStorageFails_Throws()
    {
        var repository = Repository(throwOnDownloadError: true, wrongKey: true);

        await Assert.CatchAsync<RequestFailedException>(() => repository.DownloadContent("a.txt"));
    }

    [Test]
    public async Task Download_OtherError_Default_ReturnsNullAndLogs()
    {
        var logger = new ListLogger();
        var repository = Repository(throwOnDownloadError: false, wrongKey: true, logger);

        Assert.That(await repository.Download("a.txt"), Is.Null);
        Assert.That(logger.Errors, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task DownloadContent_OtherError_Default_ReturnsNullAndLogs()
    {
        var logger = new ListLogger();
        var repository = Repository(throwOnDownloadError: false, wrongKey: true, logger);

        Assert.That(await repository.DownloadContent("a.txt"), Is.Null);
        Assert.That(logger.Errors, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task OptIn_OtherError_IsLoggedOnceAndOriginalExceptionIsThrown()
    {
        var logger = new ListLogger();
        var repository = Repository(throwOnDownloadError: true, wrongKey: true, logger);

        var ex = await Assert.CatchAsync<RequestFailedException>(() => repository.Download("a.txt"));
        Assert.That(ex!.Status, Is.EqualTo(403));
        Assert.That(logger.Errors, Has.Count.EqualTo(1));
        Assert.That(logger.Errors[0], Is.SameAs(ex));

        var ex2 = await Assert.CatchAsync<RequestFailedException>(() => repository.DownloadContent("a.txt"));
        Assert.That(ex2!.Status, Is.EqualTo(403));
        Assert.That(logger.Errors, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task OptIn_MissingBlob_ReturnsNullWithoutLoggingAnError()
    {
        var logger = new ListLogger();
        var repository = Repository(throwOnDownloadError: true, wrongKey: false, logger);
        await repository.Upload("x", "present.txt");

        Assert.That(await repository.Download("missing.txt"), Is.Null);
        Assert.That(await repository.DownloadContent("missing.txt"), Is.Null);
        Assert.That(logger.Errors, Is.Empty);
    }

    [Test]
    public async Task OptIn_MissingContainer_ReturnsNullWithoutLoggingAnError()
    {
        var logger = new ListLogger();
        var repository = Repository(throwOnDownloadError: true, wrongKey: false, logger);

        Assert.That(await repository.Download("a.txt"), Is.Null);
        Assert.That(await repository.DownloadContent("a.txt"), Is.Null);
        Assert.That(logger.Errors, Is.Empty);
    }

    [Test]
    public async Task OptIn_ExistingBlob_StillDownloads()
    {
        var repository = Repository(throwOnDownloadError: true, wrongKey: false);
        await repository.Upload("hello", "h.txt");

        Assert.That((await repository.DownloadContent("h.txt"))?.ToString(), Is.EqualTo("hello"));
        using var stream = await repository.Download("h.txt");
        Assert.That(stream, Is.Not.Null);
    }

    // A wrong account key makes Azurite answer 403 (AuthenticationFailed) at once, so the SDK does not retry.
    private BlobStorageRepository Repository(bool throwOnDownloadError, bool wrongKey, ListLogger? logger = null) =>
        new(
            Options.Create(new Settings
            {
                ConnectionString = wrongKey
                    ? "DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=d3Jvbmcta2V5LXdyb25nLWtleS13cm9uZy1rZXk=;BlobEndpoint=http://127.0.0.1:10000/devstoreaccount1;"
                    : Azurite.ConnectionString,
                Container = container,
                ThrowOnDownloadError = throwOnDownloadError
            }),
            logger ?? (ILogger<BlobStorageRepository>)NullLogger<BlobStorageRepository>.Instance);

    private sealed class ListLogger : ILogger<BlobStorageRepository>
    {
        public List<Exception?> Errors { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Error)
                lock (Errors) Errors.Add(exception);
        }
    }

    private BlobStorageRepository UnreachableRepository() =>
        new(
            Options.Create(new Settings
            {
                ConnectionString = "DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://127.0.0.1:1/devstoreaccount1;",
                Container = container
            }),
            NullLogger<BlobStorageRepository>.Instance);
}
