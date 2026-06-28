# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

PhoenixPointSaveKit is a C# library that reads and writes Phoenix Point save files (`.zsav`). A save is a gzip-compressed, custom binary serialization stream (the game's `Base.Serialization` format). The library parses it into a navigable `SaveValue` tree and writes it back with a **byte-exact** round-trip of the decompressed payload, so saves can be edited surgically.

## Build and Test Commands

```bash
# Build
dotnet build src/PhoenixPointSaveKit.sln

# Test
dotnet test src/PhoenixPointSaveKit.sln

# Test with the CI logger
dotnet test --logger GitHubActions src/PhoenixPointSaveKit.sln

# A single test
dotnet test src/PhoenixPointSaveKit.Tests/PhoenixPointSaveKit.Tests.csproj --filter "FullyQualifiedName~RoundTrip"
```

## Architecture

The library is a faithful codec for the on-disk container format — it does **not** model game semantics (that is planned, see the roadmap in `README.md`).

### Layers

- **`Values/`** — the node model. `SaveValue` is the base; concrete kinds are `SaveEmpty`, `SaveScalar`, `SaveStringRef`, `SaveString`, `SaveArray`, `SaveObject` (with `SaveMember`). `SaveValueKind` mirrors the on-disk type tags and **must not be reordered**.
- **`SaveKeyTable`** — interned member names, stored at the end of the file. Indices are append-only and stable; `SaveStringRef` and member keys index into it.
- **`Internal/`** — the binary codec. `SaveBinaryReader` parses decompressed bytes into a tree; `SaveBinaryWriter` serializes a tree back (using size back-patching). `BinaryConstants` holds the header magic.
- **`SaveFile`** — the public entry point. Handles gzip (de)compression, builds the `SaveKeyTable`, attaches it to every `SaveObject` (so name-based access works), and exposes `Load`/`Save`/`FromCompressed`/`FromDecompressed`/`ToCompressedBytes`/`ToDecompressedBytes`.

### The on-disk format (reverse-engineered)

- gzip wrapper. Decompressed: `uint32` magic `0xAB15134F`, then a root value, then a key table (an array of strings) at the end.
- Each value: one-byte tag + payload. Fixed-width tags (bool…double, 4-byte `StringRef`) have no length prefix. Variable-width tags (`String`, `Array`, `Object`) are followed by a 4-byte size **that counts the size field itself plus the body** (so body length = size − 4).
- Object body: repeated (`StringRef` key, value) pairs. Strings use .NET `BinaryWriter` encoding (7-bit length + UTF-8). No checksum.

## Conventions

- Library targets `netstandard2.0;net10.0`; tests target `net10.0`. Because of `netstandard2.0`, **do not use .NET 6+ BCL APIs** (e.g. `ArgumentNullException.ThrowIfNull`) in the library — PolySharp polyfills language features, not BCL methods. Modern C# *language* features are fine.
- Tests are xUnit + Shouldly. Round-trip fidelity is the core invariant — keep it covered.
- The library has `InternalsVisibleTo` for the test project, so tests can drive `Internal/` codec types directly.

## CI/CD

- CI: `.github/workflows/dotnet-ci.yml` runs `dotnet test` on PRs and pushes to `master`.
- CD: `.github/workflows/dotnet-cd.yml` semantic-versions via tags and publishes to NuGet + GitHub Packages on push to `master` under `src/PhoenixPointSaveKit/**`.
- Uses the .NET 10.0.x SDK in CI.

## Testing Against Real Saves

Real `.zsav` fixtures are **not** committed (they contain a player's campaign). Drop a `.zsav` into `src/PhoenixPointSaveKit.Tests/Fixtures/` locally to exercise the fixture-based round-trip test; it is skipped when absent.
