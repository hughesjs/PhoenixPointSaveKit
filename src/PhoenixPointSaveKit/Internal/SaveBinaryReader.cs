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
                return new SaveScalar(kind, reader.ReadBytes(SaveScalar.WidthOf(kind)));

            case SaveValueKind.StringRef:
                return new SaveStringRef(reader.ReadInt32());

            case SaveValueKind.String:
                _ = reader.ReadInt32(); // size; the string self-delimits via its own length prefix
                return new SaveString(reader.ReadString());

            case SaveValueKind.Array:
                return ReadArray(reader);

            case SaveValueKind.Object:
                return ReadObject(reader);

            default:
                throw new InvalidDataException($"Unknown value tag {(byte)kind} at offset {reader.BaseStream.Position - 1}.");
        }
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
        return sizeFieldStart + size;
    }

    private static void EnsureExactEnd(BinaryReader reader, long expectedEnd, SaveValueKind kind)
    {
        if (reader.BaseStream.Position != expectedEnd)
        {
            throw new InvalidDataException(
                $"{kind} overran its declared size: position {reader.BaseStream.Position}, expected {expectedEnd}.");
        }
    }
}
