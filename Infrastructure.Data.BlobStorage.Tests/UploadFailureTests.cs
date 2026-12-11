using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace Infrastructure.Data.BlobStorage.Tests;

public class UploadFailureTests
{
    private sealed class CapturingLogger : ILogger<BlobStorageRepository>
    {
        public List<(LogLevel Level, EventId EventId, Exception? Exception, string Message, IReadOnlyList<KeyValuePair<string, object?>> State)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Entries.Add((logLevel, eventId, exception, formatter(state, exception),
                state as IReadOnlyList<KeyValuePair<string, object?>> ?? []));
    }

    private sealed class Node
    {
        public Node? Self { get; set; }
    }

    private static BlobStorageRepository CreateRepository(ILogger<BlobStorageRepository> logger) =>
        new(
            Options.Create(new Settings
            {
                ConnectionString = "DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://127.0.0.1:1/devstoreaccount1;",
                Container = "unit-tests"
            }),
            logger);

    [Test]
    public async Task Upload_WhenSerializationFails_LogsOnceAndRethrowsTheOriginalException()
    {
        var logger = new CapturingLogger();
        var repository = CreateRepository(logger);
        var node = new Node();
        node.Self = node; // reference cycle: JsonSerializer.Serialize throws

        var thrown = await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => repository.Upload(node, "a.json"));

        Assert.That(logger.Entries, Has.Count.EqualTo(1));
        Assert.That(logger.Entries[0].Level, Is.EqualTo(LogLevel.Error));
        Assert.That(logger.Entries[0].EventId.Id, Is.EqualTo(1));
        Assert.That(ReferenceEquals(logger.Entries[0].Exception, thrown), Is.True, "the logged exception is the thrown one");
    }

    [Test]
    public void Upload_NeverReturnsNullTask()
    {
        var repository = CreateRepository(new CapturingLogger());
        var node = new Node();
        node.Self = node;

        Task? task = null;
        Assert.DoesNotThrow(() => task = repository.Upload(node, "a.json"));

        Assert.That(task, Is.Not.Null);
        Assert.That(task!.IsFaulted, Is.True);
    }

    [Test]
    public async Task Upload_WhenItFails_LogsUploadFailedWithTypeAndFileNameButWithoutContent()
    {
        var logger = new CapturingLogger();
        var repository = CreateRepository(logger);
        var node = new Node();
        node.Self = node;

        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => repository.Upload(node, "secret.json"));

        var entry = logger.Entries.Single();
        Assert.That(entry.EventId.Id, Is.EqualTo(1));
        Assert.That(entry.EventId.Name, Is.EqualTo("UploadFailed"));
        Assert.That(entry.Message, Does.Contain(typeof(Node).FullName).And.Contain("secret.json"));
        Assert.That(entry.State.Select(p => p.Key), Is.EquivalentTo(new[] { "typeName", "fileName", "{OriginalFormat}" }));
    }

    [Test]
    public void Upload_OfAString_DoesNotLogTheContent()
    {
        var logger = new CapturingLogger();
        var repository = CreateRepository(logger);

        Assert.That(async () => await repository.Upload("TOP-SECRET-CONTENT", "s.txt"), Throws.Exception);

        var entry = logger.Entries.Single();
        Assert.That(entry.EventId.Id, Is.EqualTo(1));
        Assert.That(entry.Message, Does.Not.Contain("TOP-SECRET-CONTENT"));
        Assert.That(entry.State.Select(p => p.Value?.ToString()), Has.None.Contain("TOP-SECRET-CONTENT"));
    }

    [Test]
    public async Task Download_WhenItFails_LogsDownloadFailedOnceWithTheFileName()
    {
        var logger = new CapturingLogger();
        var repository = CreateRepository(logger);

        var result = await repository.Download("missing.txt");

        Assert.That(result, Is.Null);
        var entry = logger.Entries.Single();
        Assert.That(entry.Level, Is.EqualTo(LogLevel.Error));
        Assert.That(entry.EventId.Id, Is.EqualTo(2));
        Assert.That(entry.EventId.Name, Is.EqualTo("DownloadFailed"));
        Assert.That(entry.Message, Does.Contain("missing.txt"));
        Assert.That(entry.Exception, Is.Not.Null);
    }

    [Test]
    public async Task DownloadContent_WhenItFails_LogsDownloadFailedOnce()
    {
        var logger = new CapturingLogger();
        var repository = CreateRepository(logger);

        var result = await repository.DownloadContent("missing.txt");

        Assert.That(result, Is.Null);
        var entry = logger.Entries.Single();
        Assert.That(entry.EventId.Id, Is.EqualTo(2));
        Assert.That(entry.EventId.Name, Is.EqualTo("DownloadFailed"));
    }
}
