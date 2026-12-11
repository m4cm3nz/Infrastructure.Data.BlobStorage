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

Known defects are tracked in the issues
[#4](https://github.com/m4cm3nz/Infrastructure.Data.BlobStorage/issues/4),
[#6](https://github.com/m4cm3nz/Infrastructure.Data.BlobStorage/issues/6),
[#7](https://github.com/m4cm3nz/Infrastructure.Data.BlobStorage/issues/7) and
[#8](https://github.com/m4cm3nz/Infrastructure.Data.BlobStorage/issues/8).

## Compatibility and versioning

| Package version | Target framework | Status |
|---|---|---|
| 10.x | net10.0 | Supported (not published on nuget.org yet) |
| 8.x | net8.0 | Not supported (.NET 8 support ended on 2026-11-10) |
| 6.x | net6.0 | Not supported |
| 2.x | net5.0 | Not supported |
| 1.x | netcoreapp3.1 | Not supported |

The major version follows the .NET version (8.x → net8.0, 10.x → net10.0). Minor and patch versions follow
Semantic Versioning: they never break the public API. Breaking changes only ship in a major version, are listed
under "Breaking changes" in the [CHANGELOG](https://github.com/m4cm3nz/Infrastructure.Data.BlobStorage/blob/master/CHANGELOG.md), and come with migration notes. Members are marked
`[Obsolete]` for at least one minor version before they are removed.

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
