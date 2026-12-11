# Contributing

Thank you for your interest in contributing to **Infrastructure.Data.BlobStorage**.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Any editor: Visual Studio, Rider, or VS Code with the C# extension
- [Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite) (only for integration tests, once they exist)

## Setting up

```bash
git clone https://github.com/m4cm3nz/Infrastructure.Data.BlobStorage.git
cd Infrastructure.Data.BlobStorage
dotnet restore
dotnet build
dotnet test
```

## How to contribute

### Reporting a bug

Open an issue using the **Bug report** template. Include a minimal reproduction snippet.

### Proposing a feature

Open an issue using the **Feature request** template **before writing any code**, so the design can be discussed first.
For a large PR, open the issue first.

### Submitting a pull request

1. Fork the repository and create a branch from `master`.
2. Make your changes following the conventions below.
3. Run `dotnet build` and `dotnet test`. Both must pass with zero warnings.
4. Update the `[Unreleased]` section of `CHANGELOG.md`.
5. Open a PR against `master` using the provided template.

## Conventions

### Testing

- Every public behavior must have at least one test.
- Tests live in `Infrastructure.Data.BlobStorage.Tests` (NUnit today; the move to xunit.v3 is planned).
- Tests that need Blob Storage run against Azurite, never against a real account.

### Commit messages

Use [Conventional Commits](https://www.conventionalcommits.org/). Put the issue number in the PR title.

```
feat: add CancellationToken to Upload (#5)
fix: dispose upload streams (#6)
docs: update README (#14)
chore: bump version to 10.0.1
```

### Breaking changes

Breaking changes ship only in a major version. Mark a member `[Obsolete]` for at least one minor version before you
remove it. Add a "Breaking changes" entry to the CHANGELOG and migration notes. The package validation in
`dotnet pack` fails when the public API breaks.

Until 10.0.0 is published, CI also compares the public API with the published 8.0.0 package. Run the same check
locally with `eng/check-api-compat.sh` (needs the .NET 10 SDK and network access). Remove this check after 10.0.0 is
published.

## Branch and release model

- `master` is the stable branch. Open a PR for every change. Do not commit to `master`.
- Merge PRs with a merge commit.
- A tag `vX.Y.Z` runs the publish workflow, which pushes the package to nuget.org with NuGet Trusted Publishing.
