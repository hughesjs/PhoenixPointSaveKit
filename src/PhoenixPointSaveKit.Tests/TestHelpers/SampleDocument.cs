using System.Collections.Generic;
using PhoenixPointSaveKit.Values;

namespace PhoenixPointSaveKit.Tests.TestHelpers;

/// <summary>
/// Builds a representative save document exercising every value kind, for codec round-trip tests.
/// </summary>
internal static class SampleDocument
{
    public static readonly IReadOnlyList<string> Keys = ["Version", "Title", "Tags", "Nested", "Flag"];

    private const int VersionKey = 0;
    private const int TitleKey = 1;
    private const int TagsKey = 2;
    private const int NestedKey = 3;
    private const int FlagKey = 4;

    public static SaveObject BuildRoot()
    {
        SaveObject nested = new();
        nested.Members.Add(new SaveMember(FlagKey, SaveScalar.Bool(false)));
        nested.Members.Add(new SaveMember(VersionKey, SaveScalar.Long(123456789012L)));

        SaveArray tags = new(
        [
            new SaveString("alpha"),
            SaveScalar.Int(2),
            SaveScalar.Bool(true),
            SaveEmpty.Instance,
            new SaveStringRef(TitleKey)
        ]);

        SaveObject root = new();
        root.Members.Add(new SaveMember(VersionKey, SaveScalar.Int(7)));
        root.Members.Add(new SaveMember(TitleKey, new SaveString("Phoenix")));
        root.Members.Add(new SaveMember(TagsKey, tags));
        root.Members.Add(new SaveMember(NestedKey, nested));
        root.Members.Add(new SaveMember(FlagKey, SaveScalar.Double(3.5)));
        return root;
    }
}
