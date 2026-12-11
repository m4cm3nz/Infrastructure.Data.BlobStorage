using Microsoft.Extensions.Logging;
using System;

namespace Infrastructure.Data.BlobStorage
{
    internal static partial class BlobStorageLog
    {
        [LoggerMessage(
            EventId = 1,
            EventName = "UploadFailed",
            Level = LogLevel.Error,
            Message = "Could not upload {typeName} to file {fileName}")]
        public static partial void UploadFailed(ILogger logger, Exception exception, string typeName, string fileName);

        [LoggerMessage(
            EventId = 2,
            EventName = "DownloadFailed",
            Level = LogLevel.Error,
            Message = "Could not download file {fileName}")]
        public static partial void DownloadFailed(ILogger logger, Exception exception, string fileName);
    }
}
