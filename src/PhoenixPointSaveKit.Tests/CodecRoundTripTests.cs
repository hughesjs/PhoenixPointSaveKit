using System.Collections.Generic;
using PhoenixPointSaveKit.Internal;
using PhoenixPointSaveKit.Tests.TestHelpers;
using PhoenixPointSaveKit.Values;

namespace PhoenixPointSaveKit.Tests;

public sealed class CodecRoundTripTests
{
    [Fact]
    public void SampleDocument_SerializesAndParsesBackByteForByte()
    {
        SaveObject root = SampleDocument.BuildRoot();
        IReadOnlyList<string> keys = SampleDocument.Keys;

        byte[] first = SaveBinaryWriter.Write(root, keys);
        (SaveValue parsed, IReadOnlyList<string> parsedKeys) = SaveBinaryReader.Read(first);
        byte[] second = SaveBinaryWriter.Write(parsed, parsedKeys);

        second.ShouldBe(first);
        parsedKeys.ShouldBe(keys);
    }

    [Fact]
    public void ParsedTree_HasExpectedShapeAndValues()
    {
        byte[] bytes = SaveBinaryWriter.Write(SampleDocument.BuildRoot(), SampleDocument.Keys);

        (SaveValue parsed, _) = SaveBinaryReader.Read(bytes);

        SaveObject root = parsed.ShouldBeOfType<SaveObject>();
        root.Members.Count.ShouldBe(5);
        root.Members[0].Value.ShouldBeOfType<SaveScalar>().AsInt().ShouldBe(7);
        root.Members[1].Value.ShouldBeOfType<SaveString>().Value.ShouldBe("Phoenix");

        SaveArray tags = root.Members[2].Value.ShouldBeOfType<SaveArray>();
        tags.Items.Count.ShouldBe(5);
        tags.Items[3].ShouldBeOfType<SaveEmpty>();
        tags.Items[4].ShouldBeOfType<SaveStringRef>().KeyId.ShouldBe(1);

        SaveObject nested = root.Members[3].Value.ShouldBeOfType<SaveObject>();
        nested.Members[1].Value.ShouldBeOfType<SaveScalar>().AsLong().ShouldBe(123456789012L);
        root.Members[4].Value.ShouldBeOfType<SaveScalar>().AsDouble().ShouldBe(3.5);
    }

    [Theory]
    [MemberData(nameof(Scalars))]
    public void EveryScalarKind_RoundTrips(SaveScalar scalar, object expected)
    {
        SaveObject root = new();
        root.Members.Add(new SaveMember(0, scalar));

        byte[] bytes = SaveBinaryWriter.Write(root, ["x"]);
        (SaveValue parsed, _) = SaveBinaryReader.Read(bytes);

        SaveScalar result = ((SaveObject)parsed).Members[0].Value.ShouldBeOfType<SaveScalar>();
        result.Kind.ShouldBe(scalar.Kind);
        result.BoxedValue.ShouldBe(expected);
    }

    public static IEnumerable<object[]> Scalars() =>
    [
        [SaveScalar.Bool(true), true],
        [SaveScalar.Byte(200), (byte)200],
        [SaveScalar.SByte(-5), (sbyte)-5],
        [SaveScalar.Char('Q'), 'Q'],
        [SaveScalar.Short(-12345), (short)-12345],
        [SaveScalar.UShort(54321), (ushort)54321],
        [SaveScalar.Int(int.MinValue), int.MinValue],
        [SaveScalar.UInt(uint.MaxValue), uint.MaxValue],
        [SaveScalar.Long(long.MinValue), long.MinValue],
        [SaveScalar.ULong(ulong.MaxValue), ulong.MaxValue],
        [SaveScalar.Float(3.14159f), 3.14159f],
        [SaveScalar.Double(2.718281828459045), 2.718281828459045]
    ];

    [Fact]
    public void NonSaveMagic_Throws()
    {
        byte[] garbage = [0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07];

        Should.Throw<System.IO.InvalidDataException>(() => SaveBinaryReader.Read(garbage));
    }
}
