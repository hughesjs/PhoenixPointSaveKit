using System;
using System.IO;
using PhoenixPointSaveKit.Internal;
using PhoenixPointSaveKit.Tests.TestHelpers;
using PhoenixPointSaveKit.Values;

namespace PhoenixPointSaveKit.Tests;

public sealed class SaveFileTests
{
    private static byte[] SampleDecompressed() =>
        SaveBinaryWriter.Write(SampleDocument.BuildRoot(), SampleDocument.Keys);

    [Fact]
    public void FromDecompressed_ThenToDecompressed_IsByteIdentical()
    {
        byte[] decompressed = SampleDecompressed();

        SaveFile save = SaveFile.FromDecompressed(decompressed);

        save.ToDecompressedBytes().ShouldBe(decompressed);
    }

    [Fact]
    public void CompressedRoundTrip_PreservesDecompressedPayload()
    {
        byte[] decompressed = SampleDecompressed();
        SaveFile save = SaveFile.FromDecompressed(decompressed);

        byte[] compressed = save.ToCompressedBytes();
        SaveFile reloaded = SaveFile.FromCompressed(compressed);

        reloaded.ToDecompressedBytes().ShouldBe(decompressed);
    }

    [Fact]
    public void Root_ResolvesMembersByName()
    {
        SaveFile save = SaveFile.FromDecompressed(SampleDecompressed());

        save.Root.MemberNames.ShouldBe(["Version", "Title", "Tags", "Nested", "Flag"]);
        save.Root["Title"].ShouldBeOfType<SaveString>().Value.ShouldBe("Phoenix");
        ((SaveObject)save.Root["Nested"])["Version"].ShouldBeOfType<SaveScalar>().AsLong().ShouldBe(123456789012L);
    }

    [Fact]
    public void Set_ReplacesExistingMemberValue()
    {
        SaveFile save = SaveFile.FromDecompressed(SampleDecompressed());

        save.Root.Set("Title", new SaveString("Pandoravirus"));

        save.Root["Title"].ShouldBeOfType<SaveString>().Value.ShouldBe("Pandoravirus");
        SaveFile reloaded = SaveFile.FromDecompressed(save.ToDecompressedBytes());
        reloaded.Root["Title"].ShouldBeOfType<SaveString>().Value.ShouldBe("Pandoravirus");
    }

    [Fact]
    public void Set_NewMember_AppendsKeyAndMember()
    {
        SaveFile save = SaveFile.FromDecompressed(SampleDecompressed());
        int keysBefore = save.Keys.Count;

        save.Root.Set("Difficulty", SaveScalar.Int(3));

        save.Keys.Count.ShouldBe(keysBefore + 1);
        SaveFile reloaded = SaveFile.FromDecompressed(save.ToDecompressedBytes());
        reloaded.Root["Difficulty"].ShouldBeOfType<SaveScalar>().AsInt().ShouldBe(3);
    }

    [Fact]
    public void FileRoundTrip_ViaLoadAndSavePaths()
    {
        byte[] decompressed = SampleDecompressed();
        string path = Path.Combine(Path.GetTempPath(), $"ppsk-{Guid.NewGuid():N}.zsav");
        try
        {
            SaveFile.FromDecompressed(decompressed).Save(path);
            SaveFile.Load(path).ToDecompressedBytes().ShouldBe(decompressed);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void StreamRoundTrip_ViaLoadAndSaveStreams()
    {
        byte[] decompressed = SampleDecompressed();

        using MemoryStream compressed = new();
        SaveFile.FromDecompressed(decompressed).Save(compressed);
        compressed.Position = 0;

        SaveFile.Load(compressed).ToDecompressedBytes().ShouldBe(decompressed);
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Should.Throw<ArgumentNullException>(() => SaveFile.Load((Stream)null!));
        Should.Throw<ArgumentNullException>(() => SaveFile.FromCompressed(null!));
        Should.Throw<ArgumentNullException>(() => SaveFile.FromDecompressed(null!));

        SaveFile save = SaveFile.FromDecompressed(SampleDecompressed());
        Should.Throw<ArgumentNullException>(() => save.Save((Stream)null!));
    }
}
