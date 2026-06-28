namespace PhoenixPointSaveKit.Internal;

/// <summary>
/// On-disk constants for the Phoenix Point <c>BinStream</c> save format.
/// </summary>
internal static class BinaryConstants
{
    /// <summary>The four-byte little-endian header magic (<c>0xAB15134F</c>).</summary>
    public const uint HeaderMagic = 2870285135u;
}
