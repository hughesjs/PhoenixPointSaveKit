using System;
using System.Collections.Generic;
using System.IO;
using PhoenixPointSaveKit.Internal;
using PhoenixPointSaveKit.Tests.TestHelpers;
using PhoenixPointSaveKit.Values;

namespace PhoenixPointSaveKit.Tests;

public sealed class ValueModelTests
{
    private static byte[] SampleDecompressed() =>
        SaveBinaryWriter.Write(SampleDocument.BuildRoot(), SampleDocument.Keys);

    // ---- SaveObject name resolution ----

    [Fact]
    public void DetachedObject_NameAccess_Throws()
    {
        SaveObject detached = new();
        detached.Members.Add(new SaveMember(0, SaveScalar.Int(1)));

        Should.Throw<InvalidOperationException>(() => _ = detached["anything"]);
        Should.Throw<InvalidOperationException>(() => detached.TryGet("x", out _));
    }

    [Fact]
    public void DuplicateMemberNames_FirstWins_AndSetReplacesFirst()
    {
        SaveKeyTable keys = new(["a"]);
        SaveObject obj = new() { KeyTable = keys };
        obj.Members.Add(new SaveMember(0, SaveScalar.Int(1)));
        obj.Members.Add(new SaveMember(0, SaveScalar.Int(2)));

        ((SaveScalar)obj["a"]).AsInt().ShouldBe(1);

        obj.Set("a", SaveScalar.Int(9));
        ((SaveScalar)obj.Members[0].Value).AsInt().ShouldBe(9);
        ((SaveScalar)obj.Members[1].Value).AsInt().ShouldBe(2);
    }

    [Fact]
    public void MissingMember_BehavesPerAccessor()
    {
        SaveObject obj = new() { KeyTable = new SaveKeyTable(["a"]) };

        Should.Throw<KeyNotFoundException>(() => _ = obj["a"]);
        obj.TryGet("a", out SaveValue? value).ShouldBeFalse();
        value.ShouldBeNull();
        obj.GetOrNull("a").ShouldBeNull();
    }

    [Fact]
    public void Set_NullValue_Throws()
    {
        SaveObject obj = new() { KeyTable = new SaveKeyTable(["a"]) };
        Should.Throw<ArgumentNullException>(() => obj.Set("a", null!));
    }

    [Fact]
    public void Set_NameAlreadyInternedButNotAMember_AppendsWithoutGrowingTable()
    {
        SaveFile save = SaveFile.FromDecompressed(SampleDecompressed());
        SaveObject nested = (SaveObject)save.Root["Nested"]; // has Flag + Version, not Title
        int keysBefore = save.Keys.Count;

        nested.Set("Title", SaveScalar.Int(9)); // "Title" is already interned (used by the root)

        save.Keys.Count.ShouldBe(keysBefore);
        ((SaveScalar)nested["Title"]).AsInt().ShouldBe(9);
    }

    // ---- SaveScalar ----

    [Fact]
    public void SaveScalar_WrongRawLength_Throws() =>
        Should.Throw<ArgumentException>(() => new SaveScalar(SaveValueKind.Int, [0x00, 0x01]));

    [Fact]
    public void SaveScalar_NonScalarKind_Throws() =>
        Should.Throw<ArgumentException>(() => new SaveScalar(SaveValueKind.Object, []));

    [Fact]
    public void SaveScalar_AccessorKindMismatch_Throws() =>
        Should.Throw<InvalidOperationException>(() => SaveScalar.Int(1).AsBoolean());

    // ---- null guards ----

    [Fact]
    public void SaveString_NullSetter_Throws()
    {
        SaveString s = new("x");
        Should.Throw<ArgumentNullException>(() => s.Value = null!);
    }

    [Fact]
    public void SaveMember_NullValueSetter_Throws()
    {
        SaveMember m = new(0, SaveScalar.Int(1));
        Should.Throw<ArgumentNullException>(() => m.Value = null!);
    }

    [Fact]
    public void SaveArray_NullElementInConstructor_Throws() =>
        Should.Throw<ArgumentException>(() => new SaveArray([SaveScalar.Int(1), null!]));

    // ---- SaveKeyTable ----

    [Fact]
    public void KeyTable_GetOrAdd_AppendsNewAndReusesExisting()
    {
        SaveKeyTable table = new(["a", "b"]);
        table.GetOrAdd("a").ShouldBe(0);
        table.GetOrAdd("c").ShouldBe(2);
        table.Count.ShouldBe(3);
    }

    [Fact]
    public void KeyTable_DuplicatesPreservedButResolveToFirst()
    {
        SaveKeyTable table = new(["dup", "dup", "x"]);
        table.Count.ShouldBe(3);
        table.Names.ShouldBe(["dup", "dup", "x"]);
        table.Id("dup").ShouldBe(0);
        table.Name(1).ShouldBe("dup");
    }

    [Fact]
    public void KeyTable_BadLookups_Throw()
    {
        SaveKeyTable table = new(["a"]);
        Should.Throw<KeyNotFoundException>(() => table.Id("missing"));
        Should.Throw<ArgumentOutOfRangeException>(() => table.Name(5));
    }

    // ---- referential integrity ----

    [Fact]
    public void Validate_PassesForGoodFile_ThrowsForDanglingKeyId()
    {
        SaveFile save = SaveFile.FromDecompressed(SampleDecompressed());
        Should.NotThrow(save.Validate);

        save.Root.Members[0].KeyId = 9999;

        Should.Throw<InvalidDataException>(save.Validate);
        Should.Throw<InvalidDataException>(() => save.ToDecompressedBytes());
    }
}
