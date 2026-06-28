using System;
using System.Collections.Generic;
using PhoenixPointSaveKit.Tests.TestHelpers;
using PhoenixPointSaveKit.Values;

namespace PhoenixPointSaveKit.Tests;

/// <summary>
/// Round-trip fidelity at the format's boundaries: empty containers, edge-case strings, deep nesting,
/// special floats, and duplicate key tables — the places a size or encoding regression surfaces first.
/// </summary>
public sealed class FidelityEdgeCaseTests
{
    [Fact]
    public void EmptyContainersAndKeyTable_RoundTrip()
    {
        SaveObject root = new();
        root.Members.Add(new SaveMember(0, new SaveArray()));
        root.Members.Add(new SaveMember(1, new SaveObject()));

        (SaveValue parsed, _) = RoundTrip.Assert(root, ["arr", "obj"]);

        SaveObject parsedRoot = parsed.ShouldBeOfType<SaveObject>();
        parsedRoot.Members[0].Value.ShouldBeOfType<SaveArray>().Items.ShouldBeEmpty();
        parsedRoot.Members[1].Value.ShouldBeOfType<SaveObject>().Members.ShouldBeEmpty();
    }

    [Fact]
    public void CompletelyEmptyObjectRoot_AndEmptyKeyTable_RoundTrip()
    {
        RoundTrip.Assert(new SaveObject(), []);
    }

    [Theory]
    [InlineData("")]
    [InlineData("café")]
    [InlineData("Ω ⚡ 🎮 — multibyte")]
    [InlineData("a string long enough to need a multi-byte 7-bit length prefix " +
                "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public void Strings_RoundTrip(string value)
    {
        SaveObject root = new();
        root.Members.Add(new SaveMember(0, new SaveString(value)));

        (SaveValue parsed, _) = RoundTrip.Assert(root, ["s"]);

        ((SaveObject)parsed).Members[0].Value.ShouldBeOfType<SaveString>().Value.ShouldBe(value);
    }

    [Fact]
    public void DeepNesting_AndObjectInsideArray_RoundTripsAndResolvesByName()
    {
        // root = { list: [ { name: "deep" } ] }
        SaveObject inner = new();
        inner.Members.Add(new SaveMember(1, new SaveString("deep")));
        SaveObject root = new();
        root.Members.Add(new SaveMember(0, new SaveArray([inner])));

        byte[] bytes = RoundTrip.Assert(root, ["list", "name"]).Bytes;

        // Through the public API, name resolution must work on an object nested inside an array,
        // which exercises SaveFile.AttachKeyTable's array recursion.
        SaveFile save = SaveFile.FromDecompressed(bytes);
        SaveArray list = save.Root["list"].ShouldBeOfType<SaveArray>();
        list.Items[0].ShouldBeOfType<SaveObject>()["name"].ShouldBeOfType<SaveString>().Value.ShouldBe("deep");
    }

    [Theory]
    [MemberData(nameof(SpecialFloats))]
    public void SpecialFloatingPointValues_RoundTripByteForByte(SaveScalar scalar)
    {
        SaveObject root = new();
        root.Members.Add(new SaveMember(0, scalar));

        (SaveValue parsed, _) = RoundTrip.Assert(root, ["f"]);

        SaveScalar result = ((SaveObject)parsed).Members[0].Value.ShouldBeOfType<SaveScalar>();
        result.Raw.ShouldBe(scalar.Raw);
    }

    public static IEnumerable<object[]> SpecialFloats() =>
    [
        [SaveScalar.Float(float.NaN)],
        [SaveScalar.Float(float.PositiveInfinity)],
        [SaveScalar.Float(float.NegativeInfinity)],
        [SaveScalar.Float(-0.0f)],
        [SaveScalar.Double(double.NaN)],
        [SaveScalar.Double(double.NegativeInfinity)],
        [SaveScalar.Double(-0.0)]
    ];

    [Fact]
    public void NegativeZero_PreservesItsDistinctBytes()
    {
        // -0.0f and 0.0f compare equal as values but differ in bytes; the codec must keep them distinct.
        SaveScalar.Float(-0.0f).Raw.ShouldNotBe(SaveScalar.Float(0.0f).Raw);
    }

    [Fact]
    public void DuplicateKeyTableEntries_RoundTripVerbatim()
    {
        // A duplicated key name must survive load->save unchanged (the key table is preserved verbatim, not
        // re-interned), otherwise indices shift and byte-exactness breaks.
        SaveObject root = new();
        root.Members.Add(new SaveMember(0, SaveScalar.Int(1)));
        root.Members.Add(new SaveMember(2, SaveScalar.Int(2)));

        byte[] bytes = RoundTrip.Assert(root, ["dup", "dup", "other"]).Bytes;

        SaveFile save = SaveFile.FromDecompressed(bytes);
        save.Keys.Count.ShouldBe(3);
        save.Keys.Names.ShouldBe(["dup", "dup", "other"]);
        save.ToDecompressedBytes().ShouldBe(bytes);
    }
}
