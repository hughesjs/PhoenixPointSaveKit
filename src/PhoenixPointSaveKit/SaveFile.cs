using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using PhoenixPointSaveKit.Internal;
using PhoenixPointSaveKit.Values;

namespace PhoenixPointSaveKit;

/// <summary>
/// A loaded Phoenix Point save (<c>.zsav</c>): the object graph plus its key table.
/// </summary>
/// <remarks>
/// A <c>.zsav</c> is a gzip-compressed <c>BinStream</c> document. Loading decompresses and parses it into a
/// navigable tree of <see cref="SaveValue"/> nodes; saving serializes and re-compresses it. The decompressed
/// payload round-trips byte-for-byte, so an unmodified load/save pair reproduces the original content exactly.
/// </remarks>
public sealed class SaveFile
{
    private SaveFile(SaveObject root, SaveKeyTable keys)
    {
        Root = root;
        Keys = keys;
    }

    /// <summary>Gets the root object of the save graph.</summary>
    public SaveObject Root { get; }

    /// <summary>Gets the save's interned key names.</summary>
    public SaveKeyTable Keys { get; }

    /// <summary>Loads a save from a <c>.zsav</c> file on disk.</summary>
    /// <param name="path">The path to the <c>.zsav</c> file.</param>
    public static SaveFile Load(string path) => FromCompressed(File.ReadAllBytes(path));

    /// <summary>Loads a save from a stream of gzip-compressed <c>.zsav</c> bytes.</summary>
    /// <param name="compressed">A readable stream positioned at the start of the compressed save.</param>
    public static SaveFile Load(Stream compressed)
    {
        if (compressed is null)
        {
            throw new ArgumentNullException(nameof(compressed));
        }

        using MemoryStream buffer = new();
        compressed.CopyTo(buffer);
        return FromCompressed(buffer.ToArray());
    }

    /// <summary>Parses a save from raw gzip-compressed <c>.zsav</c> bytes.</summary>
    /// <param name="compressed">The compressed save bytes.</param>
    public static SaveFile FromCompressed(byte[] compressed)
    {
        if (compressed is null)
        {
            throw new ArgumentNullException(nameof(compressed));
        }

        return FromDecompressed(Decompress(compressed));
    }

    /// <summary>Parses a save from already-decompressed <c>BinStream</c> bytes.</summary>
    /// <param name="decompressed">The decompressed save bytes.</param>
    public static SaveFile FromDecompressed(byte[] decompressed)
    {
        if (decompressed is null)
        {
            throw new ArgumentNullException(nameof(decompressed));
        }

        (SaveValue root, IReadOnlyList<string> keys) = SaveBinaryReader.Read(decompressed);
        if (root is not SaveObject rootObject)
        {
            throw new InvalidDataException($"Save root was {root.Kind}, expected an object.");
        }

        SaveKeyTable table = new(keys);
        AttachKeyTable(rootObject, table);
        return new SaveFile(rootObject, table);
    }

    /// <summary>Writes the save as a <c>.zsav</c> file on disk.</summary>
    /// <param name="path">The destination path.</param>
    public void Save(string path) => File.WriteAllBytes(path, ToCompressedBytes());

    /// <summary>Writes the gzip-compressed save to a stream.</summary>
    /// <param name="destination">A writable destination stream.</param>
    public void Save(Stream destination)
    {
        if (destination is null)
        {
            throw new ArgumentNullException(nameof(destination));
        }

        byte[] compressed = ToCompressedBytes();
        destination.Write(compressed, 0, compressed.Length);
    }

    /// <summary>Serializes and gzip-compresses the save to a <c>.zsav</c> byte array.</summary>
    /// <remarks>
    /// The compressed bytes are not guaranteed to equal the original file's bytes — gzip output depends on the
    /// compressor — so do not compare compressed files to detect a no-op edit. Only the decompressed payload
    /// (<see cref="ToDecompressedBytes"/>) round-trips exactly.
    /// </remarks>
    public byte[] ToCompressedBytes() => Compress(ToDecompressedBytes());

    /// <summary>Serializes the save to its decompressed <c>BinStream</c> byte array.</summary>
    /// <exception cref="InvalidDataException">A key reference points outside the key table (see <see cref="Validate"/>).</exception>
    public byte[] ToDecompressedBytes() => SaveBinaryWriter.Write(Root, Keys.Names);

    /// <summary>
    /// Checks referential integrity: throws if any member key or <see cref="Values.SaveStringRef"/> value points
    /// outside the key table. <see cref="ToDecompressedBytes"/> runs the same check before serializing.
    /// </summary>
    /// <exception cref="InvalidDataException">A key id is outside the key table.</exception>
    public void Validate() => SaveBinaryWriter.ValidateKeyIds(Root, Keys.Count);

    private static void AttachKeyTable(SaveValue value, SaveKeyTable table)
    {
        switch (value)
        {
            case SaveObject obj:
                obj.KeyTable = table;
                foreach (SaveMember member in obj.Members)
                {
                    AttachKeyTable(member.Value, table);
                }

                break;

            case SaveArray array:
                foreach (SaveValue item in array.Items)
                {
                    AttachKeyTable(item, table);
                }

                break;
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

    private static byte[] Compress(byte[] decompressed)
    {
        using MemoryStream output = new();
        using (GZipStream gzip = new(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(decompressed, 0, decompressed.Length);
        }

        return output.ToArray();
    }
}
