# Changelog

All notable changes to this project are documented in this file. The format is based on
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed
- Package validation now uses 10.0.0 as the baseline (`PackageValidationBaselineVersion`): `dotnet pack` fails when the public API breaks 10.0.0. The temporary CI check against 8.0.0 (`eng/check-api-compat.sh`, `.config/dotnet-tools.json`) is removed (#40).

## [10.0.0] - 2026-12-11

The first `net10.0` version on nuget.org (the latest there is 8.0.0). It does not break 8.0.0 clients: only the target
framework changes, and CI checks the public API against the published 8.0.0 package. No code change is needed to
upgrade. Optional: set `Settings.ThrowOnDownloadError` (see Added) and review the log changes (see Changed).

### Added
- `BlobStorageRepository.ExistsAsync(string, CancellationToken)`: truly asynchronous check that uses `BlobClient.ExistsAsync`. It implements the `IBlobStorage.ExistsAsync` default interface method of Infrastructure.Data.Abstractions 10.1.0. The other `CancellationToken` overloads are planned in v10.1.0 (#9) (#5).
- `Settings.ThrowOnDownloadError` (default `false`): opt-in setting for `Download` and `DownloadContent`. When `true`, they return `null` only when the blob or its container does not exist, and log `DownloadFailed` once and rethrow the original exception for every other failure. The default is unchanged (log and return `null`); v11.0.0 plans to change it (#30) (#8).
- CI check of the public API against the published 8.0.0 package (`eng/check-api-compat.sh`, Microsoft ApiCompat tool pinned in `.config/dotnet-tools.json`, package verified by SHA-512). The `build-and-test` job fails on any break. Temporary: remove it after 10.0.0 is published and set `PackageValidationBaselineVersion` to 10.0.0 (follow-up).
- Integration test project `Infrastructure.Data.BlobStorage.IntegrationTests` against Azurite (upload, download, `DownloadContent`, exists, missing blob, automatic container creation, and the regression tests for #4, #6 and #8). The tests skip with a clear reason when Azurite does not answer on `127.0.0.1:10000`, and fail instead when `AZURITE_REQUIRED=true`.
- CI starts Azurite (`mcr.microsoft.com/azure-storage/azurite:3.38.0`, pinned by digest) as a service container, so the integration tests run on every push and pull request.
- CI workflow (`.github/workflows/ci.yml`): build and tests on every push and pull request to `master`, plus a CI status badge in the README.
- Publish workflow (`.github/workflows/publish.yml`): on a `vX.Y.Z` tag, checks the tag against the csproj `<Version>`, builds, tests, packs the library and pushes it to nuget.org with NuGet Trusted Publishing (OIDC).
- Action lockfile (`.github/workflows/actions.lock`) that pins every action to an exact commit, and the `verify-lockfile` workflow that checks it on every push and pull request to `master`.
- `LICENSE` file (MIT), shared `.editorconfig` and Dependabot configuration (`.github/dependabot.yml`: NuGet and GitHub Actions, weekly).
- The package now contains the XML documentation file (`GenerateDocumentationFile`).
- Package validation (`EnablePackageValidation`) runs on every `dotnet pack`. It has no baseline version yet, because no 10.x version is published.

### Changed
- `Infrastructure.Data.Abstractions` 10.0.0 -> 10.1.0 (additive, no breaking change) (#5).
- Tests use NUnit 5 (`NUnit` 5.0.0, `NUnit3TestAdapter` 6.4.0, `NUnit.Analyzers` 4.15.0, `Microsoft.NET.Test.Sdk` 18.13.0, `coverlet.collector` 10.1.1) with a new fixture instance per test and parallel execution (`AssemblyConfig.cs`, enforced by `ConventionTests`). The unit test file is now UTF-8 and keeps the accented `Serviço` sample. There is no `global.json`.
- Documentation follows the shared standard: new README (Installation, Quick start, usage, compatibility and versioning, building and testing), `CONTRIBUTING.md`, `CODE_OF_CONDUCT.md`, issue and pull request templates, and an updated repository `CLAUDE.md`.
- Package metadata: `RepositoryType` is `git` (was `c#`), the repository and project URLs have no `.git` suffix, `PackageId` and `Title` are explicit, and the description is new.
- `NeutralLanguage` is `en` (was `pt-BR`). The library has no resources, so there is no runtime effect.
- The package README is packed as `README.md` (was `readme.md`), the same name as the file in the repository.
- `dotnet build` no longer creates a `.nupkg` (`GeneratePackageOnBuild` removed). Use `dotnet pack`.

- Log output of `BlobStorageRepository` (#7). Failures are now logged by internal `[LoggerMessage]` methods, still at level `Error`: upload failure is EventId 1 `UploadFailed`, download failure is EventId 2 `DownloadFailed` (it was EventId 1 `Upload Error`, the same as upload). The text is in English (it was Portuguese). The upload log no longer contains the blob content, only the type name and the file name. If you filter or alert on EventId 1 or on the Portuguese text, update the rule: use EventId 2 for download failures and match the new English text.

### Deprecated
- `LogMessages` (public static class): its methods are marked `[Obsolete]` because the package no longer uses them. They keep the same signatures and behavior (same Portuguese text and EventIds). No removal is planned (#7).

### Fixed
- `Exists(string)` no longer blocks on an async call (`.GetAwaiter().GetResult()`); it uses the synchronous SDK method `BlobClient.Exists()`. Same signature and same result, and it is not obsolete (#5).
- Container creation on upload uses `CreateIfNotExistsAsync` instead of a check followed by a create, so concurrent first uploads to a new container no longer fail with `ContainerAlreadyExists` (#5).
- `Upload<T>` is now `async`. It never returns a `null` task, logs `UploadFailed` once when the upload fails (including failures that happen after the first `await`) and rethrows the original exception. If the content cannot be serialized for the log message, the log uses a placeholder, so the original exception is never hidden (#4).
- The `MemoryStream`s of the upload path are now disposed after the upload finishes. The uploaded bytes do not change (UTF-8 without BOM for strings, the same indented camelCase JSON for objects), and new integration tests compare the raw bytes (#6).
