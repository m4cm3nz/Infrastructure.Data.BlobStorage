using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Infrastructure.Data.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Threading;
using System.Threading.Tasks;

namespace Infrastructure.Data.BlobStorage
{
    public class BlobStorageRepository : IBlobStorage, IDownloadContent
    {
        private readonly ILogger<BlobStorageRepository> logger;
        private readonly BlobServiceClient blobServiceClient;
        private readonly string container;
        private readonly bool throwOnDownloadError;

        private readonly JsonSerializerOptions _jsonSerializerOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
            WriteIndented = true
        };

        public BlobStorageRepository(
                IOptions<Settings> options,
                ILogger<BlobStorageRepository> logger)
        {

            if (options?.Value == null)
                throw new Exception("No options settings was provided");

            this.logger = logger ?? throw new Exception("No logger provider was defined.");

            blobServiceClient = options.Value.UseDefaultAzureCredential ?
                new BlobServiceClient(new Uri(options.Value.UrlContainer), new DefaultAzureCredential()) :
                new BlobServiceClient(options.Value.ConnectionString);

            container = options.Value.Container;
            throwOnDownloadError = options.Value.ThrowOnDownloadError;
        }
        private BlobClient GetBlobClientFrom(string fileName)
        {
            var blobContainerClient = blobServiceClient.GetBlobContainerClient(container);
            return blobContainerClient.GetBlobClient(fileName);
        }

        private async Task<BlobContainerClient> CreateContainerIfNotExistsAsync(string containerName)
        {
            var blobContainerClient = blobServiceClient
                .GetBlobContainerClient(containerName);

            if (!blobContainerClient.Exists())

                blobContainerClient = await blobServiceClient.CreateBlobContainerAsync(
                   containerName);

            return blobContainerClient;
        }

        private async Task UploadFromString(string content, string fileName)
        {
            byte[] byteArray = Encoding.UTF8.GetBytes(content);
            await using var stream = new MemoryStream(byteArray);
            await Upload(stream, fileName);
        }

        private async Task UploadFromObject<T>(T content, string fileName)
        {
            await using var memoryStream = new MemoryStream();

            await WriteJsonAsync(
                memoryStream,
                content,
                _jsonSerializerOptions);

            await Upload(memoryStream, fileName);
        }

        private async Task Upload(MemoryStream stream, string fileName)
        {
            var blobContainerClient = await CreateContainerIfNotExistsAsync(container);
            var blobClient = blobContainerClient.GetBlobClient(fileName);
            await blobClient.UploadAsync(stream, true);
        }

        public async Task<BinaryData> DownloadContent(string fileName)
        {
            try
            {
                var blobClient = GetBlobClientFrom(fileName);
                var response = await blobClient.DownloadContentAsync();
                return response.Value.Content;
            }
            catch (Exception ex) when (throwOnDownloadError && IsNotFound(ex))
            {
                return null;
            }
            catch (Exception ex)
            {
                LogMessages.DownloadFailed(logger, fileName, ex);

                if (throwOnDownloadError)
                    throw;

                return null;
            }
        }

        public async Task<Stream> Download(string fileName)
        {
            try
            {
                var blobClient = GetBlobClientFrom(fileName);
                var response = await blobClient.DownloadAsync();
                return response.Value.Content;
            }
            catch (Exception ex) when (throwOnDownloadError && IsNotFound(ex))
            {
                return null;
            }
            catch (Exception ex)
            {
                LogMessages.DownloadFailed(logger, fileName, ex);

                if (throwOnDownloadError)
                    throw;

                return null;
            }
        }

        // Same rule as BlobClient.Exists: a missing blob or a missing container means "not found".
        private static bool IsNotFound(Exception ex) =>
            ex is RequestFailedException { Status: 404 } rfe &&
            (rfe.ErrorCode == "BlobNotFound" || rfe.ErrorCode == "ContainerNotFound");

        public bool Exists(string fileName)
        {
            var blobClient = GetBlobClientFrom(fileName);

            return blobClient.ExistsAsync()
                .GetAwaiter()
                .GetResult().Value;
        }

        public async Task Upload<T>(T content, string fileName)
        {
            try
            {
                await ((content is string) ?
                    UploadFromString(content.ToString(), fileName) :
                    UploadFromObject(content, fileName));
            }
            catch (Exception ex)
            {
                LogMessages.UploadFailed(logger, typeof(T).FullName, fileName, DescribeContent(content), ex);
                throw;
            }
        }

        // Builds the value for the UploadFailed log. It must never throw: a failure here
        // (for example a reference cycle) would hide the original exception.
        private string DescribeContent<T>(T content)
        {
            try
            {
                return (content is string) ? content.ToString() : JsonSerializer.Serialize(content);
            }
            catch (Exception)
            {
                return "(content could not be serialized)";
            }
        }

        public static async Task WriteJsonAsync<T>(
           Stream stream,
           T @object,
           JsonSerializerOptions jsonSerializerOptions = default,
           bool resetStream = true,
           CancellationToken cancellationToken = default)
        {
            if (!stream.CanWrite)
                throw new NotSupportedException("Can't read from stream.");

            await JsonSerializer.SerializeAsync(stream, @object, jsonSerializerOptions, cancellationToken);

            if (resetStream && stream.CanSeek)
                stream.Seek(0, SeekOrigin.Begin);
        }
    }
}
