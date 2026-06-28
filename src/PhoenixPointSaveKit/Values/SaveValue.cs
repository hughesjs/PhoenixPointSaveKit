namespace PhoenixPointSaveKit.Values;

/// <summary>
/// Base type for every node in a parsed Phoenix Point save graph.
/// </summary>
/// <remarks>
/// A save is a tree of <see cref="SaveValue"/> nodes plus a key table (see
/// <see cref="PhoenixPointSaveKit.SaveKeyTable"/>). The concrete node types are
/// <see cref="SaveEmpty"/>, <see cref="SaveScalar"/>, <see cref="SaveStringRef"/>,
/// <see cref="SaveString"/>, <see cref="SaveArray"/> and <see cref="SaveObject"/>.
/// </remarks>
public abstract class SaveValue
{
    private protected SaveValue()
    {
    }

    /// <summary>Gets the wire type of this value.</summary>
    public abstract SaveValueKind Kind { get; }
}
