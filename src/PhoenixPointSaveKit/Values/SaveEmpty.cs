namespace PhoenixPointSaveKit.Values;

/// <summary>
/// An absent value — the serialized representation of <c>null</c>.
/// </summary>
public sealed class SaveEmpty : SaveValue
{
    /// <summary>The shared singleton instance.</summary>
    public static readonly SaveEmpty Instance = new();

    private SaveEmpty()
    {
    }

    /// <inheritdoc />
    public override SaveValueKind Kind => SaveValueKind.Empty;
}
