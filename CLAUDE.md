# CLAUDE.md

Guide for coding agents working in this repository. It stands alone.

`Infrastructure.Data.BlobStorage` is a NuGet package (`net10.0`): an Azure Blob Storage implementation of the
`IBlobStorage` and `IDownloadContent` interfaces from `Infrastructure.Data.Abstractions`.

## Layout

- `Infrastructure.Data.BlobStorage/`: the library.
- `Infrastructure.Data.BlobStorage.Tests/`: unit tests.
- `Infrastructure.Data.BlobStorage.IntegrationTests/`: integration tests against Azurite.
- `.github/workflows/`: `ci.yml`, `publish.yml`, `verify-lockfile.yml`, `actions.lock`.

## Commands

```bash
dotnet build
dotnet test
dotnet test --filter FullyQualifiedName~WriteJsonAsyncTest
dotnet pack Infrastructure.Data.BlobStorage/Infrastructure.Data.BlobStorage.csproj -c Release -o ./nupkg
```

- `dotnet build` does not create a package. `dotnet pack` does, and runs the package validation.
- The integration tests (`Infrastructure.Data.BlobStorage.IntegrationTests`) need [Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite)
  on `127.0.0.1:10000`. They skip when it does not answer; `AZURITE_REQUIRED=true` makes them fail (CI sets it).
- `eng/check-api-compat.sh` checks the public API against the published 8.0.0 package (temporary: remove it after
  10.0.0 is published and set `PackageValidationBaselineVersion`).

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
- Errors in `Download`/`DownloadContent`: by default they are logged and swallowed (return `null`). With
  `Settings.ThrowOnDownloadError = true` they return `null` only for a missing blob or container and rethrow
  everything else (the default changes in v11.0.0, #30). Logging uses the internal `[LoggerMessage]` methods in
  `Repository.cs` (English; upload failure is EventId 1, download failure is EventId 2). The public `LogMessages`
  class is `[Obsolete]` and unused.
- `WriteJsonAsync` is `public static` so it can be unit tested.

## Known defects

None known for the 10.0.0 release. Open work is in the milestones `v10.1.0` (CancellationToken overloads, more
tests, nullable annotations) and `v11.0.0` (`ThrowOnDownloadError` default, #30).
