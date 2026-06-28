using System;
using System.Collections.Generic;
using System.Linq;

namespace PhoenixPointSaveKit.Values;

/// <summary>
/// A keyed collection of members, preserving on-disk member order.
/// </summary>
/// <remarks>
/// When an object is produced by the reader (or otherwise attached to a document) its
/// <see cref="KeyTable"/> is set, which enables the name-based accessors. Objects created in isolation
/// can still be manipulated by <see cref="SaveMember.KeyId"/>.
/// </remarks>
public sealed class SaveObject : SaveValue
{
    /// <inheritdoc />
    public override SaveValueKind Kind => SaveValueKind.Object;

    /// <summary>Gets the ordered list of members.</summary>
    public List<SaveMember> Members { get; } = [];

    /// <summary>
    /// Gets the key table used to resolve member names. Attached automatically for objects read from a save
    /// (the setter is internal, so only the loader can attach a table — this prevents a mismatched one).
    /// </summary>
    public SaveKeyTable? KeyTable { get; internal set; }

    /// <summary>Gets the value of the first member with the given name.</summary>
    /// <param name="name">The member name.</param>
    /// <returns>The member value.</returns>
    /// <exception cref="KeyNotFoundException">No member with that name exists.</exception>
    /// <exception cref="InvalidOperationException">No key table is attached to this object.</exception>
    public SaveValue this[string name] =>
        TryGet(name, out SaveValue? value) ? value! : throw new KeyNotFoundException($"No member named '{name}'.");

    /// <summary>Attempts to get the value of the first member with the given name.</summary>
    /// <param name="name">The member name.</param>
    /// <param name="value">The resolved value, if found.</param>
    /// <returns><c>true</c> if a member was found; otherwise <c>false</c>.</returns>
    /// <exception cref="InvalidOperationException">No key table is attached to this object.</exception>
    public bool TryGet(string name, out SaveValue? value)
    {
        SaveKeyTable table = RequireKeyTable();
        foreach (SaveMember member in Members)
        {
            if (table.Name(member.KeyId) == name)
            {
                value = member.Value;
                return true;
            }
        }

        value = null;
        return false;
    }

    /// <summary>Gets the value of the first member with the given name, or <c>null</c> if absent.</summary>
    /// <param name="name">The member name.</param>
    /// <exception cref="InvalidOperationException">No key table is attached to this object.</exception>
    public SaveValue? GetOrNull(string name) => TryGet(name, out SaveValue? value) ? value : null;

    /// <summary>Gets the member names in order.</summary>
    /// <exception cref="InvalidOperationException">No key table is attached to this object.</exception>
    public IEnumerable<string> MemberNames
    {
        get
        {
            SaveKeyTable table = RequireKeyTable();
            return Members.Select(m => table.Name(m.KeyId));
        }
    }

    /// <summary>
    /// Sets a member by name, replacing the first existing member of that name or appending a new one.
    /// </summary>
    /// <param name="name">The member name. Added to the key table if not already present.</param>
    /// <param name="value">The value to set. Must not be <c>null</c>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">No key table is attached to this object.</exception>
    public void Set(string name, SaveValue value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        SaveKeyTable table = RequireKeyTable();
        int keyId = table.GetOrAdd(name);
        foreach (SaveMember member in Members)
        {
            if (member.KeyId == keyId)
            {
                member.Value = value;
                return;
            }
        }

        Members.Add(new SaveMember(keyId, value));
    }

    private SaveKeyTable RequireKeyTable() =>
        KeyTable ?? throw new InvalidOperationException(
            "This object has no key table attached, so members cannot be resolved by name. " +
            "Use the Members list directly, or attach a SaveKeyTable.");
}
