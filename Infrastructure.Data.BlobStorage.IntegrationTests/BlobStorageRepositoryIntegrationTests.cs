using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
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
    [Ignore("Bug: see #8 (Download swallows every exception and returns null)")]
    public async Task Download_WhenStorageFails_Throws()
    {
        // Expected after #8: only a missing blob returns null; other failures throw.
        var repository = UnreachableRepository();

        await Assert.CatchAsync<Exception>(() => repository.Download("a.txt"));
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
