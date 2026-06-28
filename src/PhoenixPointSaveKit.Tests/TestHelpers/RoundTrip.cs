using System.Collections.Generic;
using PhoenixPointSaveKit.Internal;
using PhoenixPointSaveKit.Values;

namespace PhoenixPointSaveKit.Tests.TestHelpers;

/// <summary>
/// Codec round-trip helpers for tests: serialize a tree, parse it back, re-serialize, and assert the two byte
/// arrays are identical (the core fidelity invariant), returning the parsed tree for further assertions.
/// </summary>
internal static class RoundTrip
{
    public static (SaveValue Parsed, byte[] Bytes) Assert(SaveValue root, IReadOnlyList<string> keys)
    {
        byte[] first = SaveBinaryWriter.Write(root, keys);
        (SaveValue parsed, IReadOnlyList<string> parsedKeys) = SaveBinaryReader.Read(first);
        byte[] second = SaveBinaryWriter.Write(parsed, parsedKeys);
        second.ShouldBe(first);
        return (parsed, first);
    }
}
