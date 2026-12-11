# Changelog

All notable changes to this project are documented in this file. The format is based on
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- CI workflow (`.github/workflows/ci.yml`): build and tests on every push and pull request to `master`, plus a CI status badge in the README.
- Publish workflow (`.github/workflows/publish.yml`): on a `vX.Y.Z` tag, checks the tag against the csproj `<Version>`, builds, tests, packs the library and pushes it to nuget.org with NuGet Trusted Publishing (OIDC).
- Action lockfile (`.github/workflows/actions.lock`) that pins every action to an exact commit, and the `verify-lockfile` workflow that checks it on every push and pull request to `master`.
- `LICENSE` file (MIT), shared `.editorconfig` and Dependabot configuration (`.github/dependabot.yml`: NuGet and GitHub Actions, weekly).
- The package now contains the XML documentation file (`GenerateDocumentationFile`).
- Package validation (`EnablePackageValidation`) runs on every `dotnet pack`. It has no baseline version yet, because no 10.x version is published.

### Changed
- Documentation follows the shared standard: new README (Installation, Quick start, usage, compatibility and versioning, building and testing), `CONTRIBUTING.md`, `CODE_OF_CONDUCT.md`, issue and pull request templates, and an updated repository `CLAUDE.md`.
- Package metadata: `RepositoryType` is `git` (was `c#`), the repository and project URLs have no `.git` suffix, `PackageId` and `Title` are explicit, and the description is new.
- `NeutralLanguage` is `en` (was `pt-BR`). The library has no resources, so there is no runtime effect.
- The package README is packed as `README.md` (was `readme.md`), the same name as the file in the repository.
- `dotnet build` no longer creates a `.nupkg` (`GeneratePackageOnBuild` removed). Use `dotnet pack`.
