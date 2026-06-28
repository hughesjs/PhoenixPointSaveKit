using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using PhoenixPointSaveKit.Values;

namespace PhoenixPointSaveKit.Internal;

/// <summary>
/// Parses the decompressed Phoenix Point <c>BinStream</c> byte stream into a <see cref="SaveValue"/> tree.
/// </summary>
internal static class SaveBinaryReader
{
    public static (SaveValue Root, IReadOnlyList<string> Keys) Read(byte[] decompressed)
    {
        if (decompressed.Length < sizeof(uint))
        {
            throw new InvalidDataException(
                $"Stream is too small to be a Phoenix Point save ({decompressed.Length} bytes; need at least a 4-byte header).");
        }

        using MemoryStream stream = new(decompressed, writable: false);
        using BinaryReader reader = new(stream, new UTF8Encoding(false), leaveOpen: false);

        uint magic = reader.ReadUInt32();
        if (magic != BinaryConstants.HeaderMagic)
        {
            throw new InvalidDataException(
                $"Not a Phoenix Point save: header magic was 0x{magic:X8}, expected 0x{BinaryConstants.HeaderMagic:X8}.");
        }

        SaveValue root = ReadValue(reader);
        SaveValue keyTableValue = ReadValue(reader);

        if (stream.Position != stream.Length)
        {
            throw new InvalidDataException(
                $"Trailing data after key table: read {stream.Position} of {stream.Length} bytes.");
        }

        if (keyTableValue is not SaveArray keyArray)
        {
            throw new InvalidDataException($"Key table was {keyTableValue.Kind}, expected an array.");
        }

        List<string> keys = keyArray.Items
            .Select(item => item is SaveString s
                ? s.Value
                : throw new InvalidDataException($"Key table entry was {item.Kind}, expected a string."))
            .ToList();

        return (root, keys);
    }

    private static SaveValue ReadValue(BinaryReader reader)
    {
        long tagOffset = reader.BaseStream.Position;
        SaveValueKind kind = (SaveValueKind)reader.ReadByte();
        switch (kind)
        {
            case SaveValueKind.Empty:
                return SaveEmpty.Instance;

            case SaveValueKind.Bool:
            case SaveValueKind.Byte:
            case SaveValueKind.SByte:
            case SaveValueKind.Char:
            case SaveValueKind.Short:
            case SaveValueKind.UShort:
            case SaveValueKind.Int:
            case SaveValueKind.UInt:
            case SaveValueKind.Long:
            case SaveValueKind.ULong:
            case SaveValueKind.Float:
            case SaveValueKind.Double:
                return ReadScalar(reader, kind);

            case SaveValueKind.StringRef:
                return new SaveStringRef(reader.ReadInt32());

            case SaveValueKind.String:
                return ReadString(reader);

            case SaveValueKind.Array:
                return ReadArray(reader);

            case SaveValueKind.Object:
                return ReadObject(reader);

            default:
                throw new InvalidDataException($"Unknown value tag {(byte)kind} at offset {tagOffset}.");
        }
    }

    private static SaveScalar ReadScalar(BinaryReader reader, SaveValueKind kind)
    {
        int width = SaveScalar.WidthOf(kind);
        // BinaryReader.ReadBytes returns a short array at end-of-stream rather than throwing, so check explicitly.
        byte[] raw = reader.ReadBytes(width);
        if (raw.Length != width)
        {
            throw new EndOfStreamException(
                $"Truncated {kind} value at offset {reader.BaseStream.Position - raw.Length}: expected {width} bytes, got {raw.Length}.");
        }

        return new SaveScalar(kind, raw);
    }

    private static SaveString ReadString(BinaryReader reader)
    {
        // The size field and the string's own length prefix are redundant; validate they agree so any value we
        // cannot reproduce byte-for-byte (corruption, padding, a non-.NET encoding) fails loudly instead of
        // round-tripping to different bytes — the same guard arrays and objects get via EnsureExactEnd.
        long end = BodyEnd(reader);
        string value = reader.ReadString();
        EnsureExactEnd(reader, end, SaveValueKind.String);
        return new SaveString(value);
    }

    private static SaveArray ReadArray(BinaryReader reader)
    {
        long end = BodyEnd(reader);
        SaveArray array = new();
        while (reader.BaseStream.Position < end)
        {
            array.Items.Add(ReadValue(reader));
        }

        EnsureExactEnd(reader, end, SaveValueKind.Array);
        return array;
    }

    private static SaveObject ReadObject(BinaryReader reader)
    {
        long end = BodyEnd(reader);
        SaveObject obj = new();
        while (reader.BaseStream.Position < end)
        {
            byte keyTag = reader.ReadByte();
            if ((SaveValueKind)keyTag != SaveValueKind.StringRef)
            {
                throw new InvalidDataException($"Expected a StringRef key tag but found {keyTag}.");
            }

            int keyId = reader.ReadInt32();
            obj.Members.Add(new SaveMember(keyId, ReadValue(reader)));
        }

        EnsureExactEnd(reader, end, SaveValueKind.Object);
        return obj;
    }

    // The size field counts itself (4 bytes) plus the body, so the body ends at (sizeFieldStart + size).
    private static long BodyEnd(BinaryReader reader)
    {
        long sizeFieldStart = reader.BaseStream.Position;
        int size = reader.ReadInt32();
        if (size < sizeof(int) || sizeFieldStart + size > reader.BaseStream.Length)
        {
            throw new InvalidDataException(
                $"Invalid size {size} at offset {sizeFieldStart} (stream length {reader.BaseStream.Length}).");
        }

        return sizeFieldStart + size;
    }

    private static void EnsureExactEnd(BinaryReader reader, long expectedEnd, SaveValueKind kind)
    {
        if (reader.BaseStream.Position != expectedEnd)
        {
            throw new InvalidDataException(
                $"{kind} did not fill its declared size: position {reader.BaseStream.Position}, expected {expectedEnd}.");
        }
    }
}
