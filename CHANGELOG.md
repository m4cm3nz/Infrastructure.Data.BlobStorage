# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- CI workflow (`.github/workflows/ci.yml`): build and tests on every push and pull request to `master`, plus a CI status badge in the README.
- Publish workflow (`.github/workflows/publish.yml`): on a `vX.Y.Z` tag, checks the tag against the csproj `<Version>`, builds, tests, packs the library and pushes it to nuget.org with NuGet Trusted Publishing (OIDC).
- Action lockfile (`.github/workflows/actions.lock`) that pins every action to an exact commit, and the `verify-lockfile` workflow that checks it on every push and pull request to `master`.

Repository tooling only: no change to the published library.
