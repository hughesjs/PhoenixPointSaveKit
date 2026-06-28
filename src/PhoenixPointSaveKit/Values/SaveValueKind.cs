namespace PhoenixPointSaveKit.Values;

/// <summary>
/// The wire type of a value in a Phoenix Point save stream.
/// </summary>
/// <remarks>
/// The numeric values match the <c>Base.Serialization.Streams.BinStream.ValueType</c> byte tags used on disk
/// and must not be reordered.
/// </remarks>
public enum SaveValueKind : byte
{
    /// <summary>
    /// Reserved invalid marker (tag 0). Never produced by the reader and never the <see cref="SaveValue.Kind"/>
    /// of a constructed node; it exists only so this enum mirrors the on-disk tag catalogue exactly.
    /// </summary>
    Invalid = 0,
    /// <summary>An absent value (a serialized <c>null</c>).</summary>
    Empty = 1,
    /// <summary>A boolean.</summary>
    Bool = 2,
    /// <summary>An unsigned 8-bit integer.</summary>
    Byte = 3,
    /// <summary>A signed 8-bit integer.</summary>
    SByte = 4,
    /// <summary>A UTF-16 code unit.</summary>
    Char = 5,
    /// <summary>A signed 16-bit integer.</summary>
    Short = 6,
    /// <summary>An unsigned 16-bit integer.</summary>
    UShort = 7,
    /// <summary>A signed 32-bit integer.</summary>
    Int = 8,
    /// <summary>An unsigned 32-bit integer.</summary>
    UInt = 9,
    /// <summary>A signed 64-bit integer.</summary>
    Long = 10,
    /// <summary>An unsigned 64-bit integer.</summary>
    ULong = 11,
    /// <summary>A 32-bit IEEE float.</summary>
    Float = 12,
    /// <summary>A 64-bit IEEE float.</summary>
    Double = 13,
    /// <summary>A reference to an interned key name (an index into the key table).</summary>
    StringRef = 14,
    /// <summary>An inline UTF-8 string.</summary>
    String = 15,
    /// <summary>An ordered list of values.</summary>
    Array = 16,
    /// <summary>A keyed collection of members.</summary>
    Object = 17
}
