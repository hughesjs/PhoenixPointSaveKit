using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using PhoenixPointSaveKit.Values;

namespace PhoenixPointSaveKit.Internal;

/// <summary>
/// Serializes a <see cref="SaveValue"/> tree back into the Phoenix Point <c>BinStream</c> byte format.
/// </summary>
internal static class SaveBinaryWriter
{
    public static byte[] Write(SaveValue root, IReadOnlyList<string> keyNames)
    {
        using MemoryStream stream = new();
        using BinaryWriter writer = new(stream, new UTF8Encoding(false), leaveOpen: true);

        writer.Write(BinaryConstants.HeaderMagic);
        WriteValue(writer, root);
        WriteKeyTable(writer, keyNames);

        writer.Flush();
        return stream.ToArray();
    }

    private static void WriteKeyTable(BinaryWriter writer, IReadOnlyList<string> keyNames)
    {
        writer.Write((byte)SaveValueKind.Array);
        WriteSized(writer, () =>
        {
            foreach (string name in keyNames)
            {
                writer.Write((byte)SaveValueKind.String);
                WriteSized(writer, () => writer.Write(name));
            }
        });
    }

    private static void WriteValue(BinaryWriter writer, SaveValue value)
    {
        switch (value)
        {
            case SaveEmpty:
                writer.Write((byte)SaveValueKind.Empty);
                break;

            case SaveScalar scalar:
                writer.Write((byte)scalar.Kind);
                writer.Write(scalar.Raw);
                break;

            case SaveStringRef stringRef:
                writer.Write((byte)SaveValueKind.StringRef);
                writer.Write(stringRef.KeyId);
                break;

            case SaveString str:
                writer.Write((byte)SaveValueKind.String);
                WriteSized(writer, () => writer.Write(str.Value));
                break;

            case SaveArray array:
                writer.Write((byte)SaveValueKind.Array);
                WriteSized(writer, () =>
                {
                    foreach (SaveValue item in array.Items)
                    {
                        WriteValue(writer, item);
                    }
                });
                break;

            case SaveObject obj:
                writer.Write((byte)SaveValueKind.Object);
                WriteSized(writer, () =>
                {
                    foreach (SaveMember member in obj.Members)
                    {
                        writer.Write((byte)SaveValueKind.StringRef);
                        writer.Write(member.KeyId);
                        WriteValue(writer, member.Value);
                    }
                });
                break;

            default:
                throw new InvalidOperationException($"Cannot serialize value of type {value.GetType().Name}.");
        }
    }

    // Writes a 4-byte size placeholder, runs the body, then backpatches the size to (end - sizeFieldStart),
    // matching the format where the size field counts itself plus the body.
    private static void WriteSized(BinaryWriter writer, Action body)
    {
        Stream stream = writer.BaseStream;
        long sizeFieldStart = stream.Position;
        writer.Write(0);
        body();
        long end = stream.Position;
        stream.Position = sizeFieldStart;
        writer.Write(checked((int)(end - sizeFieldStart)));
        stream.Position = end;
    }
}
