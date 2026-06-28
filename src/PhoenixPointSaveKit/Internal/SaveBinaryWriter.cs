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
        // Fail loudly before producing bytes if any key reference dangles, rather than emitting a file whose
        // key references point nowhere — that would be a silently corrupt save.
        ValidateKeyIds(root, keyNames.Count);

        using MemoryStream stream = new();
        using BinaryWriter writer = new(stream, new UTF8Encoding(false), leaveOpen: true);

        writer.Write(BinaryConstants.HeaderMagic);
        WriteValue(writer, root);
        WriteKeyTable(writer, keyNames);

        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>
    /// Walks the tree and throws if any <see cref="SaveStringRef"/> value or member key references a key id
    /// outside <c>[0, keyCount)</c>.
    /// </summary>
    public static void ValidateKeyIds(SaveValue value, int keyCount)
    {
        switch (value)
        {
            case SaveStringRef stringRef:
                EnsureKeyIdInRange(stringRef.KeyId, keyCount);
                break;

            case SaveArray array:
                foreach (SaveValue item in array.Items)
                {
                    ValidateKeyIds(item, keyCount);
                }

                break;

            case SaveObject obj:
                foreach (SaveMember member in obj.Members)
                {
                    EnsureKeyIdInRange(member.KeyId, keyCount);
                    ValidateKeyIds(member.Value, keyCount);
                }

                break;
        }
    }

    private static void EnsureKeyIdInRange(int keyId, int keyCount)
    {
        if (keyId < 0 || keyId >= keyCount)
        {
            throw new InvalidDataException(
                $"Key id {keyId} is outside the key table (count {keyCount}); the save would have a dangling key reference.");
        }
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
            case null:
                throw new InvalidOperationException(
                    "Encountered a null value while serializing; use SaveEmpty.Instance to represent an absent value.");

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
