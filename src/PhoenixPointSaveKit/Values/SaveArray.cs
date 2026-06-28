using System.Collections.Generic;

namespace PhoenixPointSaveKit.Values;

/// <summary>
/// An ordered list of values.
/// </summary>
public sealed class SaveArray : SaveValue
{
    /// <summary>Creates an empty array.</summary>
    public SaveArray()
    {
    }

    /// <summary>Creates an array populated with the given items.</summary>
    /// <param name="items">The initial items.</param>
    public SaveArray(IEnumerable<SaveValue> items) => Items.AddRange(items);

    /// <inheritdoc />
    public override SaveValueKind Kind => SaveValueKind.Array;

    /// <summary>Gets the ordered list of element values.</summary>
    public List<SaveValue> Items { get; } = [];
}
