using System;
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
    /// <param name="items">The initial items. None may be <c>null</c>; use <see cref="SaveEmpty.Instance"/> for an absent value.</param>
    /// <exception cref="ArgumentException">Any item is <c>null</c>.</exception>
    public SaveArray(IEnumerable<SaveValue> items)
    {
        foreach (SaveValue item in items)
        {
            Items.Add(item ?? throw new ArgumentException("Array items must not be null; use SaveEmpty.Instance.", nameof(items)));
        }
    }

    /// <inheritdoc />
    public override SaveValueKind Kind => SaveValueKind.Array;

    /// <summary>Gets the ordered list of element values.</summary>
    public List<SaveValue> Items { get; } = [];
}
