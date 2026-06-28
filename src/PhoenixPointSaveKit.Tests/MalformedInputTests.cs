using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using PhoenixPointSaveKit.Internal;
using PhoenixPointSaveKit.Tests.TestHelpers;
using PhoenixPointSaveKit.Values;

namespace PhoenixPointSaveKit.Tests;

/// <summary>
/// The codec must fail loudly on corrupt or truncated input rather than silently mis-parse it — a silently
/// wrong parse that round-trips to different bytes would destroy a save.
/// </summary>
public sealed class MalformedInputTests
{
    private static byte[] ValidBytes() =>
        SaveBinaryWriter.Write(SampleDocument.BuildRoot(), SampleDocument.Keys);

    [Fact]
    public void FileTooSmallForHeader_Throws()
    {
        Should.Throw<InvalidDataException>(() => SaveBinaryReader.Read([0x01, 0x02, 0x03]));
    }

    [Fact]
    public void BadMagic_Throws()
    {
        Should.Throw<InvalidDataException>(() => SaveBinaryReader.Read([0, 0, 0, 0, 0, 0, 0, 0]));
    }

    [Fact]
    public void TrailingDataAfterKeyTable_Throws()
    {
        byte[] bytes = [.. ValidBytes(), 0x00];

        InvalidDataException ex = Should.Throw<InvalidDataException>(() => SaveBinaryReader.Read(bytes));
        ex.Message.ShouldContain("Trailing data");
    }

    [Fact]
    public void UnknownValueTag_Throws()
    {
        // Offset 14 is the first member's value tag: magic(4) + root tag(1) + root size(4) + key StringRef(5).
        byte[] bytes = ValidBytes();
        bytes[14] = 0x7F;

        InvalidDataException ex = Should.Throw<InvalidDataException>(() => SaveBinaryReader.Read(bytes));
        ex.Message.ShouldContain("Unknown value tag");
    }

    [Fact]
    public void CorruptedContainerSize_Throws()
    {
        // Overwrite the root object's size field (offset 5..8) with a value that runs past the stream.
        byte[] bytes = ValidBytes();
        BitConverter.GetBytes(int.MaxValue).CopyTo(bytes, 5);

        Should.Throw<InvalidDataException>(() => SaveBinaryReader.Read(bytes));
    }

    [Fact]
    public void StringSizeFieldThatDisagreesWithContent_Throws()
    {
        // Build a doc with a unique string, then corrupt that string's declared size so it no longer matches
        // the bytes actually consumed. This is the C1 guard: without it the value would silently re-serialize
        // to different bytes.
        const string payload = "UNIQUE_STRING_PAYLOAD";
        SaveObject root = new();
        root.Members.Add(new SaveMember(0, new SaveString(payload)));
        byte[] bytes = SaveBinaryWriter.Write(root, ["s"]);

        int contentStart = IndexOf(bytes, Encoding.UTF8.GetBytes(payload));
        int sizeFieldStart = contentStart - 1 - sizeof(int); // 1-byte length prefix + 4-byte size field
        int declared = BitConverter.ToInt32(bytes, sizeFieldStart);
        BitConverter.GetBytes(declared + 4).CopyTo(bytes, sizeFieldStart);

        Should.Throw<InvalidDataException>(() => SaveBinaryReader.Read(bytes));
    }

    [Fact]
    public void TruncatedStream_Throws()
    {
        byte[] full = ValidBytes();
        byte[] truncated = full[..^1];

        Exception? ex = Record.Exception(() => SaveBinaryReader.Read(truncated));
        ex.ShouldNotBeNull();
        (ex is InvalidDataException or EndOfStreamException).ShouldBeTrue($"unexpected exception type {ex.GetType()}");
    }

    [Fact]
    public void RootThatIsNotAnObject_ThrowsFromSaveFile()
    {
        byte[] bytes = SaveBinaryWriter.Write(new SaveString("not an object"), ["k"]);

        Should.Throw<InvalidDataException>(() => SaveFile.FromDecompressed(bytes));
    }

    [Fact]
    public void DanglingMemberKeyId_ThrowsOnWrite()
    {
        SaveObject root = new();
        root.Members.Add(new SaveMember(99, SaveScalar.Int(1))); // key id 99 with only 1 key name

        Should.Throw<InvalidDataException>(() => SaveBinaryWriter.Write(root, ["only-one"]));
    }

    [Fact]
    public void DanglingStringRefKeyId_ThrowsOnWrite()
    {
        SaveObject root = new();
        root.Members.Add(new SaveMember(0, new SaveStringRef(42)));

        Should.Throw<InvalidDataException>(() => SaveBinaryWriter.Write(root, ["only-one"]));
    }

    [Fact]
    public void NotGzip_ThrowsFromFromCompressed()
    {
        Should.Throw<Exception>(() => SaveFile.FromCompressed([0x01, 0x02, 0x03, 0x04, 0x05]));
    }

    private static int IndexOf(byte[] haystack, byte[] needle)
    {
        for (int i = 0; i <= haystack.Length - needle.Length; i++)
        {
            bool match = true;
            for (int j = 0; j < needle.Length; j++)
            {
                if (haystack[i + j] != needle[j])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                return i;
            }
        }

        throw new InvalidOperationException("Needle not found in haystack.");
    }
}
