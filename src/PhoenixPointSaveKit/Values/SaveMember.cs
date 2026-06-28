using System;

namespace PhoenixPointSaveKit.Values;

/// <summary>
/// A single key/value entry within a <see cref="SaveObject"/>.
/// </summary>
/// <remarks>
/// The key is stored as an index into the save's key table; resolve it with
/// <see cref="PhoenixPointSaveKit.SaveKeyTable.Name(int)"/>.
/// </remarks>
public sealed class SaveMember
{
    /// <summary>Creates a member.</summary>
    /// <param name="keyId">The key-table index of the member name.</param>
    /// <param name="value">The member value.</param>
    public SaveMember(int keyId, SaveValue value)
    {
        KeyId = keyId;
        Value = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or sets the key-table index of the member name.</summary>
    public int KeyId { get; set; }

    /// <summary>Gets or sets the member value.</summary>
    public SaveValue Value { get; set; }
}
