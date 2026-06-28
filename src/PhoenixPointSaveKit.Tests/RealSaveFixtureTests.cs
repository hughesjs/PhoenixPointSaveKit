using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace PhoenixPointSaveKit.Tests;

/// <summary>
/// Round-trips any real <c>.zsav</c> dropped into <c>Fixtures/</c>. Skipped (passes trivially) when none exist,
/// because real saves are not committed to the repository.
/// </summary>
public sealed class RealSaveFixtureTests
{
    [Fact]
    public void EveryFixtureSave_RoundTripsByteForByte()
    {
        string fixtureDir = Path.Combine(AppContext.BaseDirectory, "Fixtures");
        if (!Directory.Exists(fixtureDir))
        {
            return;
        }

        string[] saves = Directory.GetFiles(fixtureDir, "*.zsav", SearchOption.AllDirectories);
        foreach (string path in saves)
        {
            byte[] originalDecompressed = Decompress(File.ReadAllBytes(path));

            SaveFile save = SaveFile.FromDecompressed(originalDecompressed);
            byte[] roundTripped = save.ToDecompressedBytes();

            roundTripped.ShouldBe(originalDecompressed, $"Round-trip differed for fixture '{Path.GetFileName(path)}'.");
        }
    }

    private static byte[] Decompress(byte[] compressed)
    {
        using MemoryStream input = new(compressed, writable: false);
        using GZipStream gzip = new(input, CompressionMode.Decompress);
        using MemoryStream output = new();
        gzip.CopyTo(output);
        return output.ToArray();
    }
}
