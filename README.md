# PhoenixPointSaveKit

[![CI](https://github.com/hughesjs/PhoenixPointSaveKit/actions/workflows/dotnet-ci.yml/badge.svg)](https://github.com/hughesjs/PhoenixPointSaveKit/actions/workflows/dotnet-ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Targets](https://img.shields.io/badge/targets-netstandard2.0%20%7C%20net10.0-512BD4)](#installing)

A byte-faithful reader and writer for [Phoenix Point](https://phoenixpoint.info/) save files (`.zsav`), written in C#.

PhoenixPointSaveKit loads a save into a navigable object graph, lets you inspect and edit it, and writes it back out. An unmodified load/save pair reproduces the original decompressed payload **byte-for-byte**, so it is safe to make small, surgical changes to a save without disturbing anything else. It is also deliberately strict: malformed or truncated input fails loudly with an offset, rather than silently mis-parsing into a save that would write back wrong.

> **Status:** early (`0.0.1-alpha`). The low-level codec is complete, hardened against corrupt input, and covered by 70 tests — including an acceptance test that round-trips a real campaign save byte-for-byte. Higher-level semantic helpers (typed views over geoscape entities, corruption diagnostics) are planned — see [Roadmap](#roadmap).

## Why

Phoenix Point has no public save editor. Saves are a gzip-compressed, custom binary serialization format (`Base.Serialization`) with no published schema. PhoenixPointSaveKit reverse-engineers that container format so saves can be read and written from .NET — for fixing corrupted saves, building editors and mod tooling, or just poking around.

## Installing

Released builds are published to **GitHub Packages** (the `hughesjs` feed) rather than nuget.org while the project is this niche. Add the feed, then reference the package:

```bash
dotnet nuget add source "https://nuget.pkg.github.com/hughesjs/index.json" \
  --name hughesjs --username <your-github-user> --password <a-github-PAT-with-read:packages>
dotnet add package PhoenixPointSaveKit
```

Targets `netstandard2.0` and `net10.0`. The `netstandard2.0` target keeps it usable from inside in-game mods (Unity/Mono), older .NET Framework apps, and .NET Core/5+.

## Usage

### Load and inspect

```csharp
using PhoenixPointSaveKit;
using PhoenixPointSaveKit.Values;

SaveFile save = SaveFile.Load("autosave.zsav");

// Objects expose their key table, so members resolve by name — at any depth.
foreach (string name in save.Root.MemberNames)
{
    Console.WriteLine(name);
}

var difficulty = (SaveScalar)save.Root["Difficulty"];
Console.WriteLine(difficulty.AsInt());
```

### Edit and save

```csharp
// Set a member by name (interns the key if it's new); or change a value in place.
save.Root.Set("Difficulty", SaveScalar.Int(2));
((SaveString)save.Root["Title"]).Value = "Renamed campaign";

// Optional: verify every key reference is intact before writing.
save.Validate();

save.Save("autosave.fixed.zsav");
```

### Handle untrusted / corrupt input

```csharp
try
{
    SaveFile save = SaveFile.Load(path);
}
catch (InvalidDataException ex)
{
    // Bad magic, a size that overruns the stream, a string whose declared size
    // disagrees with its content, trailing data, a dangling key reference, ...
    Console.Error.WriteLine($"Not a usable save: {ex.Message}");
}
```

### Round-trip guarantee

```csharp
byte[] original = File.ReadAllBytes("autosave.zsav");

SaveFile save = SaveFile.FromCompressed(original);
byte[] decompressed = save.ToDecompressedBytes();

// Re-parsing and re-serialising reproduces the decompressed payload exactly.
byte[] again = SaveFile.FromDecompressed(decompressed).ToDecompressedBytes();
// 'decompressed' and 'again' are identical.
```

(The *compressed* bytes are not guaranteed identical, because gzip output depends on the compressor — but the decompressed content the game reads is byte-exact.)

## The value model

A save is a tree of `SaveValue` nodes plus a `SaveKeyTable` of interned member names:

| Node | Meaning |
| --- | --- |
| `SaveEmpty` | a serialized `null` |
| `SaveScalar` | a fixed-width bool / integer / char / float, with typed `As*` accessors and `*` factories |
| `SaveStringRef` | a reference to a key-table name (used for member keys, and as a value) |
| `SaveString` | an inline UTF-8 string |
| `SaveArray` | an ordered list of values |
| `SaveObject` | an ordered, named collection of members |

`SaveObject` exposes `this[name]`, `TryGet`, `GetOrNull`, `MemberNames` and `Set(name, value)` when a key table is attached (which it always is for objects read from a save).

## Format notes

The on-disk format, reverse-engineered from the game's `Base.Serialization.General` and `Base.Serialization.Streams` types:

- The file is gzip-compressed. Decompressed, it is a 4-byte little-endian magic (`0xAB15134F`), a root value, then a key table at the end of the stream.
- Every value is a one-byte type tag followed by its payload. Fixed-width types (bool…double, and 4-byte `StringRef`) carry no length; variable-width types (`String`, `Array`, `Object`) carry a 4-byte size that counts itself plus the body.
- Object members are `StringRef` key + value pairs; the `StringRef` indexes the key table.
- Strings use .NET `BinaryWriter` string encoding (7-bit-encoded byte length + UTF-8).

There is no checksum, which is what makes faithful editing practical.

## Roadmap

- [x] Container codec: load / edit / save with byte-exact round-trip
- [ ] Typed graph navigation (resolve the `Types` table, index objects by id, follow references)
- [ ] Save "doctor": detect and repair known load-time corruption patterns
- [ ] A small CLI

## Disclaimer

PhoenixPointSaveKit is an unofficial, fan-made tool and is not affiliated with or endorsed by Snapshot Games. Phoenix Point is a trademark of its respective owner. Always back up your saves before editing them.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Bug reports and PRs welcome.

## License

[MIT](LICENSE).
