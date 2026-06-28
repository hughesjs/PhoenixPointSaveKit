namespace PhoenixPointSaveKit.Values;

/// <summary>
/// A reference to an interned key name, stored as an index into the save's key table.
/// </summary>
/// <remarks>
/// Object member keys are stored this way, and a <see cref="SaveStringRef"/> may also appear as a value.
/// Resolve the name via <see cref="PhoenixPointSaveKit.SaveKeyTable.Name(int)"/>.
/// </remarks>
public sealed class SaveStringRef : SaveValue
{
    /// <summary>Creates a key reference with the given key-table index.</summary>
    /// <param name="keyId">The zero-based index into the key table.</param>
    public SaveStringRef(int keyId) => KeyId = keyId;

    /// <inheritdoc />
    public override SaveValueKind Kind => SaveValueKind.StringRef;

    /// <summary>Gets or sets the zero-based index into the key table.</summary>
    public int KeyId { get; set; }
}
