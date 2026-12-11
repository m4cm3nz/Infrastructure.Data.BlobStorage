# CLAUDE.md

Guide for coding agents working in this repository. It stands alone.

`Infrastructure.Data.BlobStorage` is a NuGet package (`net10.0`): an Azure Blob Storage implementation of the
`IBlobStorage` and `IDownloadContent` interfaces from `Infrastructure.Data.Abstractions`.

## Layout

- `Infrastructure.Data.BlobStorage/`: the library.
- `Infrastructure.Data.BlobStorage.Tests/`: tests.
- `.github/workflows/`: `ci.yml`, `publish.yml`, `verify-lockfile.yml`, `actions.lock`.

## Commands

```bash
dotnet build
dotnet test
dotnet test --filter FullyQualifiedName~WriteJsonAsyncTest
dotnet pack Infrastructure.Data.BlobStorage/Infrastructure.Data.BlobStorage.csproj -c Release -o ./nupkg
```

- `dotnet build` does not create a package. `dotnet pack` does, and runs the package validation.
- Tests that hit Blob Storage need [Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite)
  on `localhost:10000-10002`. No test needs it yet.

## Public API and breaking changes

The major version follows the .NET version (8.x → net8.0, 10.x → net10.0). Minor and patch versions follow
Semantic Versioning: they never break the public API. Breaking changes only ship in a major version, are listed
under "Breaking changes" in the CHANGELOG, and come with migration notes. Members are marked `[Obsolete]` for at
least one minor version before they are removed.

## Conventions

- Conventional Commits. Put the issue number in the PR title. One change per PR. Branch from `master`, merge with a merge commit.
- Update `CHANGELOG.md` under `[Unreleased]` in the same PR (Keep a Changelog headings only).
- Everything is in English: code, comments, commits, PRs, docs.
- Use absolute links in `README.md` (it is the NuGet package README).
- After any change to `uses:` in `.github/workflows`, regenerate `actions.lock` with `gh actions-lock` and run
  `gh actions-lock --verify`.
- A tag `vX.Y.Z` must match `<Version>` in the csproj. It runs `publish.yml` (NuGet Trusted Publishing).

## Architecture

A single NuGet package (`Infrastructure.Data.BlobStorage`) with one class:

- `BlobStorageRepository` (`Repository.cs`) implements `IBlobStorage` and `IDownloadContent`. Both interfaces
  come from the **`Infrastructure.Data.Abstractions` NuGet package**, not from source. Changing a method
  signature means changing that package first (repo `m4cm3nz/Infrastructure.Data.Abstractions`).
- Configuration is `IOptions<Settings>` (`Settings.cs`). Two auth modes:
  - `UseDefaultAzureCredential = true` → `BlobServiceClient(new Uri(UrlContainer), new DefaultAzureCredential())`.
  - otherwise → `BlobServiceClient(ConnectionString)`.
  `Container` is the single container name used for all operations.
- `Upload<T>`: a `string` is written as UTF-8 bytes; any other `T` is serialized to JSON (camelCase, indented,
  `UnicodeRanges.All` encoder so accented Portuguese text is not escaped). Upload creates the container if it
  does not exist; `Download`/`DownloadContent`/`Exists` do not.
- Errors in `Download`/`DownloadContent` are logged and swallowed (return `null`). Logging goes through the
  `LoggerMessage.Define` helpers in `LogMessages.cs` (messages in Portuguese).
- `WriteJsonAsync` is `public static` so it can be unit tested. It is the only code covered by the single
  NUnit test; nothing tests against Blob Storage or Azurite yet.

## Known defects (milestone `v10.0.0`)

Remove each line when its issue is closed.

- #4: `Upload<T>` is not `async`: the `try/catch` never sees exceptions thrown by the returned task, and the catch
  path returns a `null` `Task` (awaiting it throws `NullReferenceException`).
- #5: `Exists` blocks on `ExistsAsync()` (sync-over-async); `CreateContainerIfNotExistsAsync` calls sync `Exists()`.
- #6: `MemoryStream`s in the upload path are never disposed.
- #7: Both `LogMessages` events use `EventId(1, "Upload Error")`; the download one is mislabeled.
- The test file has a mangled encoding in the Portuguese sample string (`Servi�o`).
