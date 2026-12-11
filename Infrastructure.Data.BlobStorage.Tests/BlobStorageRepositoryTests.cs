using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Threading.Tasks;
using Xunit;

namespace Infrastructure.Data.BlobStorage.Tests;

public class Fake
{
    public string Message { get; set; } = "";
}

public class BlobStorageRepositoryTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        WriteIndented = true
    };

    [Fact]
    public async Task WriteJsonAsync_RoundTripsAccentedText()
    {
        var fake = new Fake
        {
            Message = "Serviço remoto respondeu com um ou mais erros de cálculo."
        };

        using var stream = new MemoryStream();

        await BlobStorageRepository.WriteJsonAsync(stream, fake, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        using var reader = new StreamReader(stream);
        var json = await reader.ReadToEndAsync(TestContext.Current.CancellationToken);

        Assert.Contains("Serviço", json);
        Assert.Contains("\"message\"", json);

        var roundTrip = JsonSerializer.Deserialize<Fake>(json, JsonOptions);

        Assert.NotNull(roundTrip);
        Assert.Equal(fake.Message, roundTrip.Message);
    }

    [Fact]
    public async Task WriteJsonAsync_ResetsStreamPositionByDefault()
    {
        using var stream = new MemoryStream();

        await BlobStorageRepository.WriteJsonAsync(stream, new Fake { Message = "a" }, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(0, stream.Position);
    }

    [Fact]
    public async Task WriteJsonAsync_KeepsStreamPositionWhenResetIsOff()
    {
        using var stream = new MemoryStream();

        await BlobStorageRepository.WriteJsonAsync(
            stream, new Fake { Message = "a" }, JsonOptions, resetStream: false, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(stream.Position > 0);
    }

    [Fact]
    public async Task WriteJsonAsync_ThrowsWhenStreamIsNotWritable()
    {
        using var stream = new MemoryStream(new byte[1], writable: false);

        await Assert.ThrowsAsync<System.NotSupportedException>(() =>
            BlobStorageRepository.WriteJsonAsync(stream, new Fake(), JsonOptions, cancellationToken: TestContext.Current.CancellationToken));
    }
}
