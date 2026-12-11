using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace Infrastructure.Data.BlobStorage.IntegrationTests;

public class Item
{
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
}

public class BlobStorageRepositoryIntegrationTests(AzuriteFixture azurite)
    : IClassFixture<AzuriteFixture>, IAsyncLifetime
{
    // One container per test instance, so tests never share state.
    private readonly string container = "it-" + Guid.NewGuid().ToString("N");

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        if (azurite.Available)
            await azurite.CreateServiceClient().GetBlobContainerClient(container).DeleteIfExistsAsync(cancellationToken: TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Upload_CreatesContainerAutomatically()
    {
        azurite.RequireAzurite();
        var containerClient = azurite.CreateServiceClient().GetBlobContainerClient(container);
        Assert.False((await containerClient.ExistsAsync(TestContext.Current.CancellationToken)).Value);

        await azurite.CreateRepository(container).Upload("hello", "a.txt");

        Assert.True((await containerClient.ExistsAsync(TestContext.Current.CancellationToken)).Value);
    }

    [Fact]
    public async Task Upload_String_StoresUtf8Text()
    {
        azurite.RequireAzurite();
        var repository = azurite.CreateRepository(container);

        await repository.Upload("Serviço remoto", "text.txt");

        var content = await repository.DownloadContent("text.txt");
        Assert.NotNull(content);
        Assert.Equal("Serviço remoto", content.ToString());
    }

    [Fact]
    public async Task Upload_Object_StoresCamelCaseJson()
    {
        azurite.RequireAzurite();
        var repository = azurite.CreateRepository(container);

        await repository.Upload(new Item { Name = "Serviço", Quantity = 3 }, "item.json");

        var content = await repository.DownloadContent("item.json");
        Assert.NotNull(content);
        var json = content.ToString();
        Assert.Contains("\"name\": \"Serviço\"", json);
        Assert.Contains("\"quantity\": 3", json);
    }

    [Fact]
    public async Task Upload_SameNameTwice_Overwrites()
    {
        azurite.RequireAzurite();
        var repository = azurite.CreateRepository(container);

        await repository.Upload("first", "same.txt");
        await repository.Upload("second", "same.txt");

        Assert.Equal("second", (await repository.DownloadContent("same.txt"))?.ToString());
    }

    [Fact]
    public async Task Download_ReturnsStreamWithContent()
    {
        azurite.RequireAzurite();
        var repository = azurite.CreateRepository(container);
        await repository.Upload("stream content", "s.txt");

        using var stream = await repository.Download("s.txt");

        Assert.NotNull(stream);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        Assert.Equal("stream content", await reader.ReadToEndAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DownloadContent_ReturnsBinaryDataWithContent()
    {
        azurite.RequireAzurite();
        var repository = azurite.CreateRepository(container);
        await repository.Upload("binary content", "b.txt");

        var content = await repository.DownloadContent("b.txt");

        Assert.NotNull(content);
        Assert.Equal("binary content", content.ToString());
    }

    [Fact]
    public async Task Exists_IsTrueForUploadedBlobAndFalseForOthers()
    {
        azurite.RequireAzurite();
        var repository = azurite.CreateRepository(container);
        await repository.Upload("x", "present.txt");

        Assert.True(repository.Exists("present.txt"));
        Assert.False(repository.Exists("absent.txt"));
    }

    [Fact]
    public async Task Download_MissingBlob_ReturnsNull()
    {
        azurite.RequireAzurite();
        var repository = azurite.CreateRepository(container);
        await repository.Upload("x", "present.txt");

        Assert.Null(await repository.Download("missing.txt"));
    }

    [Fact]
    public async Task DownloadContent_MissingBlob_ReturnsNull()
    {
        azurite.RequireAzurite();
        var repository = azurite.CreateRepository(container);
        await repository.Upload("x", "present.txt");

        Assert.Null(await repository.DownloadContent("missing.txt"));
    }

    [Fact(Skip = "Bug: see #4 (Upload<T> returns a null Task and misses async exceptions)")]
    public async Task Upload_WhenStorageFails_ReturnsFaultedTask()
    {
        // Expected after #4: a storage failure surfaces through the returned Task.
        var repository = new BlobStorageRepository(
            Microsoft.Extensions.Options.Options.Create(new Settings
            {
                ConnectionString = "UseDevelopmentStorage=true;BlobEndpoint=http://127.0.0.1:1/devstoreaccount1;",
                Container = container
            }),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<BlobStorageRepository>.Instance);

        await Assert.ThrowsAnyAsync<Exception>(() => repository.Upload("x", "a.txt"));
    }

    [Fact(Skip = "Bug: see #8 (Download swallows every exception and returns null)")]
    public async Task Download_WhenStorageFails_Throws()
    {
        // Expected after #8: only a missing blob returns null; other failures throw.
        var repository = new BlobStorageRepository(
            Microsoft.Extensions.Options.Options.Create(new Settings
            {
                ConnectionString = "UseDevelopmentStorage=true;BlobEndpoint=http://127.0.0.1:1/devstoreaccount1;",
                Container = container
            }),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<BlobStorageRepository>.Instance);

        await Assert.ThrowsAnyAsync<Exception>(() => repository.Download("a.txt"));
    }
}
