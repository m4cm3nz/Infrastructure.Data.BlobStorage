using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Threading.Tasks;
using NUnit.Framework;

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

    [Test]
    public async Task WriteJsonAsync_RoundTripsAccentedText()
    {
        var fake = new Fake
        {
            Message = "Serviço remoto respondeu com um ou mais erros de cálculo."
        };

        using var stream = new MemoryStream();

        await BlobStorageRepository.WriteJsonAsync(stream, fake, JsonOptions);

        using var reader = new StreamReader(stream);
        var json = await reader.ReadToEndAsync();

        Assert.That(json, Does.Contain("Serviço"));
        Assert.That(json, Does.Contain("\"message\""));

        var roundTrip = JsonSerializer.Deserialize<Fake>(json, JsonOptions);

        Assert.That(roundTrip, Is.Not.Null);
        Assert.That(roundTrip!.Message, Is.EqualTo(fake.Message));
    }

    [Test]
    public async Task WriteJsonAsync_ResetsStreamPositionByDefault()
    {
        using var stream = new MemoryStream();

        await BlobStorageRepository.WriteJsonAsync(stream, new Fake { Message = "a" }, JsonOptions);

        Assert.That(stream.Position, Is.EqualTo(0));
    }

    [Test]
    public async Task WriteJsonAsync_KeepsStreamPositionWhenResetIsOff()
    {
        using var stream = new MemoryStream();

        await BlobStorageRepository.WriteJsonAsync(
            stream, new Fake { Message = "a" }, JsonOptions, resetStream: false);

        Assert.That(stream.Position, Is.GreaterThan(0));
    }

    [Test]
    public async Task WriteJsonAsync_ThrowsWhenStreamIsNotWritable()
    {
        using var stream = new MemoryStream(new byte[1], writable: false);

        await Assert.ThrowsAsync<System.NotSupportedException>(() =>
            BlobStorageRepository.WriteJsonAsync(stream, new Fake(), JsonOptions));
    }
}
