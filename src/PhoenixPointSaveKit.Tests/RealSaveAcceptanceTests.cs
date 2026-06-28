using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace PhoenixPointSaveKit.Tests;

/// <summary>
/// Acceptance tests that exercise the codec against a real Phoenix Point save committed to the repository
/// (a PII-vetted early-campaign geoscape save), plus any additional local <c>.zsav</c> files dropped into
/// <c>Fixtures/</c> for ad-hoc verification.
/// </summary>
public sealed class RealSaveAcceptanceTests
{
    private const string CommittedFixture = "real-geoscape.zsav";

    private static string FixtureDir => Path.Combine(AppContext.BaseDirectory, "Fixtures");

    [Fact]
    public void CommittedRealSave_IsPresent()
    {
        // Guards against the acceptance suite silently degrading to a no-op if the fixture ever goes missing.
        File.Exists(Path.Combine(FixtureDir, CommittedFixture))
            .ShouldBeTrue($"Committed acceptance fixture '{CommittedFixture}' was not found in the test output.");
    }

    [Fact]
    public void CommittedRealSave_DecompressedRoundTripsByteForByte()
    {
        byte[] original = Decompress(File.ReadAllBytes(Path.Combine(FixtureDir, CommittedFixture)));

        byte[] roundTripped = SaveFile.FromDecompressed(original).ToDecompressedBytes();

        roundTripped.ShouldBe(original);
    }

    [Fact]
    public void CommittedRealSave_FullGzipCycle_PreservesDecompressedPayload()
    {
        string path = Path.Combine(FixtureDir, CommittedFixture);
        byte[] original = Decompress(File.ReadAllBytes(path));

        // Load (gunzip + parse) -> Save (serialize + gzip) -> Load again, then compare decompressed payloads.
        // The compressed bytes are not expected to match (gzip output is compressor-dependent), but the
        // content the game reads must survive a full round trip through the public API.
        SaveFile loaded = SaveFile.Load(path);
        byte[] recompressed = loaded.ToCompressedBytes();
        byte[] afterCycle = SaveFile.FromCompressed(recompressed).ToDecompressedBytes();

        afterCycle.ShouldBe(original);
    }

    [Fact]
    public void CommittedRealSave_ExposesNavigableMetadata()
    {
        SaveFile save = SaveFile.Load(Path.Combine(FixtureDir, CommittedFixture));

        // A real save's root is an object with named members that resolve through the key table.
        save.Root.MemberNames.ShouldNotBeEmpty();
        save.Keys.Count.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void AdditionalLocalFixtures_RoundTripByteForByte()
    {
        if (!Directory.Exists(FixtureDir))
        {
            return;
        }

        string[] extras = Directory.GetFiles(FixtureDir, "*.zsav", SearchOption.AllDirectories)
            .Where(path => !string.Equals(Path.GetFileName(path), CommittedFixture, StringComparison.Ordinal))
            .ToArray();

        foreach (string path in extras)
        {
            byte[] original = Decompress(File.ReadAllBytes(path));
            byte[] roundTripped = SaveFile.FromDecompressed(original).ToDecompressedBytes();
            roundTripped.ShouldBe(original, $"Round-trip differed for local fixture '{Path.GetFileName(path)}'.");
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
