# Infrastructure.Data.BlobStorage

[![CI](https://github.com/m4cm3nz/Infrastructure.Data.BlobStorage/actions/workflows/ci.yml/badge.svg)](https://github.com/m4cm3nz/Infrastructure.Data.BlobStorage/actions/workflows/ci.yml) [![NuGet](https://img.shields.io/nuget/v/Infrastructure.Data.BlobStorage)](https://www.nuget.org/packages/Infrastructure.Data.BlobStorage) [![NuGet downloads](https://img.shields.io/nuget/dt/Infrastructure.Data.BlobStorage)](https://www.nuget.org/packages/Infrastructure.Data.BlobStorage) [![License](https://img.shields.io/github/license/m4cm3nz/Infrastructure.Data.BlobStorage)](https://github.com/m4cm3nz/Infrastructure.Data.BlobStorage/blob/master/LICENSE)

Azure Blob Storage implementation of the `IBlobStorage` and `IDownloadContent` interfaces from
[Infrastructure.Data.Abstractions](https://www.nuget.org/packages/Infrastructure.Data.Abstractions).
It uploads strings or JSON-serialized objects to one container and downloads them again. It targets `net10.0`.

## Installation

```bash
dotnet add package Infrastructure.Data.BlobStorage
```

## Quick start

Register the settings and the repository:

```csharp
using Infrastructure.Data.Abstractions;
using Infrastructure.Data.BlobStorage;

services.Configure<Settings>(configuration.GetSection("BlobStorage"));
services.AddSingleton<IBlobStorage, BlobStorageRepository>();
```

```json
{
  "BlobStorage": {
    "ConnectionString": "UseDevelopmentStorage=true",
    "Container": "documents"
  }
}
```

Upload and download:

```csharp
await storage.Upload(new { Name = "Ana" }, "people/ana.json");

using var stream = await storage.Download("people/ana.json");
```

## Usage

### Settings

| Property | Description |
|---|---|
| `Container` | Name of the container used for every operation. |
| `ConnectionString` | Storage connection string. Used when `UseDefaultAzureCredential` is `false`. |
| `UseDefaultAzureCredential` | When `true`, authenticates with `DefaultAzureCredential` instead of the connection string. |
| `UrlContainer` | Blob service URL. Used when `UseDefaultAzureCredential` is `true`. |
| `ThrowOnDownloadError` | Controls how `Download` and `DownloadContent` report failures. Default `false`. See [Download errors](#download-errors). |

### Operations

- `Upload<T>(content, fileName)`: a `string` is written as UTF-8 text. Any other type is written as indented camelCase JSON
  (non-ASCII characters are not escaped). An existing blob is overwritten. The container is created when it does not exist.
- `Download(fileName)`: returns the blob content as a `Stream`.
- `DownloadContent(fileName)`: returns the blob content as `BinaryData`.
- `Exists(fileName)`: returns `true` when the blob exists.

### Download errors

By default (`ThrowOnDownloadError` is `false`), `Download` and `DownloadContent` log every exception and return `null`.
A caller cannot tell a missing blob from a storage failure. The default is planned to change in v11.0.0
([#30](https://github.com/m4cm3nz/Infrastructure.Data.BlobStorage/issues/30)).

Set `ThrowOnDownloadError` to `true` to opt in to the new behavior:

- The blob or its container does not exist: the method returns `null`. Nothing is logged as an error.
- Any other failure (for example access denied or storage down): the method logs `DownloadFailed` once and rethrows
  the original exception.

```json
{
  "BlobStorage": {
    "Container": "my-container",
    "ConnectionString": "...",
    "ThrowOnDownloadError": true
  }
}
```

The key is `ThrowOnDownloadError` in the section you bind to `Settings`
(here, `services.Configure<Settings>(configuration.GetSection("BlobStorage"))`).

## Compatibility and versioning

| Package version | Target framework | Status |
|---|---|---|
| 10.x | net10.0 | Supported |
| 8.x | net8.0 | Not supported (.NET 8 support ended on 2026-11-10) |
| 6.x | net6.0 | Not supported |
| 2.x | net5.0 | Not supported |
| 1.x | netcoreapp3.1 | Not supported |

The major version follows the .NET version (8.x → net8.0, 10.x → net10.0). Minor and patch versions follow
Semantic Versioning: they never break the public API. Breaking changes only ship in a major version, are listed
under "Breaking changes" in the [CHANGELOG](https://github.com/m4cm3nz/Infrastructure.Data.BlobStorage/blob/master/CHANGELOG.md), and come with migration notes. Members are marked
`[Obsolete]` for at least one minor version before they are removed.

## Upgrading from 8.x

- Version 10.0.0 targets `net10.0`. Move your project to .NET 10 first. The public API is the same as in 8.0.0, so no code change is needed.
- Optional: set `ThrowOnDownloadError` to `true` to see download failures (see [Download errors](#download-errors)). The default stays the same until v11.0.0.
- Log changes: a download failure is now logged with EventId 2 `DownloadFailed` (it was EventId 1, the same as upload). The log text is in English. The upload log no longer contains the blob content. If you filter or alert on EventId 1 or on the old Portuguese text, update the rule.

## Building and testing

```bash
dotnet build
dotnet test
```

The unit tests (`Infrastructure.Data.BlobStorage.Tests`) need no external service. The integration tests
(`Infrastructure.Data.BlobStorage.IntegrationTests`) need the [Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite)
emulator on `127.0.0.1:10000`. Without it they skip with a clear reason. Set `AZURITE_REQUIRED=true` to make them fail
instead (CI does this). Start Azurite with Docker:

```bash
docker run -d -p 10000-10002:10000-10002 mcr.microsoft.com/azure-storage/azurite azurite --blobHost 0.0.0.0 --skipApiVersionCheck
```

## Contributing

See [CONTRIBUTING.md](https://github.com/m4cm3nz/Infrastructure.Data.BlobStorage/blob/master/CONTRIBUTING.md).

## License

MIT. See [LICENSE](https://github.com/m4cm3nz/Infrastructure.Data.BlobStorage/blob/master/LICENSE).
