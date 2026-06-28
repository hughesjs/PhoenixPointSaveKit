using System;

namespace PhoenixPointSaveKit.Values;

/// <summary>
/// A fixed-width scalar value (boolean, integer, character or floating point).
/// </summary>
/// <remarks>
/// The on-disk little-endian bytes are preserved verbatim in <see cref="Raw"/> so that a parse/serialize
/// round-trip is byte-exact. Use the <c>As*</c> accessors to read the value and the static factories to create one.
/// The <c>As*</c> accessors and <see cref="BoxedValue"/> throw <see cref="InvalidOperationException"/> if the
/// scalar's <see cref="Kind"/> does not match the requested type. <see cref="Raw"/> is exposed by reference and
/// not defensively copied; treat its contents as read-only to preserve round-trip fidelity.
/// </remarks>
public sealed class SaveScalar : SaveValue
{
    private static readonly bool PlatformIsLittleEndian = BitConverter.IsLittleEndian;

    /// <summary>Creates a scalar from its wire kind and little-endian payload bytes.</summary>
    /// <param name="kind">The scalar kind. Must be one of the fixed-width numeric/boolean kinds.</param>
    /// <param name="raw">The little-endian payload, whose length must match <paramref name="kind"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="raw"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="kind"/> is not a fixed-width scalar, or <paramref name="raw"/> has the wrong length for it.</exception>
    public SaveScalar(SaveValueKind kind, byte[] raw)
    {
        if (raw is null)
        {
            throw new ArgumentNullException(nameof(raw));
        }

        int expected = WidthOf(kind);
        if (raw.Length != expected)
        {
            throw new ArgumentException($"{kind} expects {expected} byte(s) but got {raw.Length}.", nameof(raw));
        }

        Kind = kind;
        Raw = raw;
    }

    /// <inheritdoc />
    public override SaveValueKind Kind { get; }

    /// <summary>Gets the raw little-endian payload bytes exactly as stored on disk.</summary>
    public byte[] Raw { get; }

    /// <summary>Creates a <see cref="SaveValueKind.Bool"/> scalar.</summary>
    public static SaveScalar Bool(bool value) => new(SaveValueKind.Bool, [value ? (byte)1 : (byte)0]);

    /// <summary>Creates a <see cref="SaveValueKind.Byte"/> scalar.</summary>
    public static SaveScalar Byte(byte value) => new(SaveValueKind.Byte, [value]);

    /// <summary>Creates an <see cref="SaveValueKind.SByte"/> scalar.</summary>
    public static SaveScalar SByte(sbyte value) => new(SaveValueKind.SByte, [unchecked((byte)value)]);

    /// <summary>Creates a <see cref="SaveValueKind.Char"/> scalar.</summary>
    public static SaveScalar Char(char value) => new(SaveValueKind.Char, LittleEndian(BitConverter.GetBytes(value)));

    /// <summary>Creates a <see cref="SaveValueKind.Short"/> scalar.</summary>
    public static SaveScalar Short(short value) => new(SaveValueKind.Short, LittleEndian(BitConverter.GetBytes(value)));

    /// <summary>Creates a <see cref="SaveValueKind.UShort"/> scalar.</summary>
    public static SaveScalar UShort(ushort value) => new(SaveValueKind.UShort, LittleEndian(BitConverter.GetBytes(value)));

    /// <summary>Creates an <see cref="SaveValueKind.Int"/> scalar.</summary>
    public static SaveScalar Int(int value) => new(SaveValueKind.Int, LittleEndian(BitConverter.GetBytes(value)));

    /// <summary>Creates a <see cref="SaveValueKind.UInt"/> scalar.</summary>
    public static SaveScalar UInt(uint value) => new(SaveValueKind.UInt, LittleEndian(BitConverter.GetBytes(value)));

    /// <summary>Creates a <see cref="SaveValueKind.Long"/> scalar.</summary>
    public static SaveScalar Long(long value) => new(SaveValueKind.Long, LittleEndian(BitConverter.GetBytes(value)));

    /// <summary>Creates a <see cref="SaveValueKind.ULong"/> scalar.</summary>
    public static SaveScalar ULong(ulong value) => new(SaveValueKind.ULong, LittleEndian(BitConverter.GetBytes(value)));

    /// <summary>Creates a <see cref="SaveValueKind.Float"/> scalar.</summary>
    public static SaveScalar Float(float value) => new(SaveValueKind.Float, LittleEndian(BitConverter.GetBytes(value)));

    /// <summary>Creates a <see cref="SaveValueKind.Double"/> scalar.</summary>
    public static SaveScalar Double(double value) => new(SaveValueKind.Double, LittleEndian(BitConverter.GetBytes(value)));

    /// <summary>Reads the value as a <see cref="bool"/>.</summary>
    public bool AsBoolean() => Read(SaveValueKind.Bool).Raw[0] != 0;

    /// <summary>Reads the value as a <see cref="byte"/>.</summary>
    public byte AsByte() => Read(SaveValueKind.Byte).Raw[0];

    /// <summary>Reads the value as an <see cref="sbyte"/>.</summary>
    public sbyte AsSByte() => unchecked((sbyte)Read(SaveValueKind.SByte).Raw[0]);

    /// <summary>Reads the value as a <see cref="char"/>.</summary>
    public char AsChar() => BitConverter.ToChar(HostOrder(Read(SaveValueKind.Char).Raw), 0);

    /// <summary>Reads the value as a <see cref="short"/>.</summary>
    public short AsShort() => BitConverter.ToInt16(HostOrder(Read(SaveValueKind.Short).Raw), 0);

    /// <summary>Reads the value as a <see cref="ushort"/>.</summary>
    public ushort AsUShort() => BitConverter.ToUInt16(HostOrder(Read(SaveValueKind.UShort).Raw), 0);

    /// <summary>Reads the value as an <see cref="int"/>.</summary>
    public int AsInt() => BitConverter.ToInt32(HostOrder(Read(SaveValueKind.Int).Raw), 0);

    /// <summary>Reads the value as a <see cref="uint"/>.</summary>
    public uint AsUInt() => BitConverter.ToUInt32(HostOrder(Read(SaveValueKind.UInt).Raw), 0);

    /// <summary>Reads the value as a <see cref="long"/>.</summary>
    public long AsLong() => BitConverter.ToInt64(HostOrder(Read(SaveValueKind.Long).Raw), 0);

    /// <summary>Reads the value as a <see cref="ulong"/>.</summary>
    public ulong AsULong() => BitConverter.ToUInt64(HostOrder(Read(SaveValueKind.ULong).Raw), 0);

    /// <summary>Reads the value as a <see cref="float"/>.</summary>
    public float AsFloat() => BitConverter.ToSingle(HostOrder(Read(SaveValueKind.Float).Raw), 0);

    /// <summary>Reads the value as a <see cref="double"/>.</summary>
    public double AsDouble() => BitConverter.ToDouble(HostOrder(Read(SaveValueKind.Double).Raw), 0);

    /// <summary>Boxes the value into its natural CLR type, for display or dynamic inspection.</summary>
    public object BoxedValue => Kind switch
    {
        SaveValueKind.Bool => AsBoolean(),
        SaveValueKind.Byte => AsByte(),
        SaveValueKind.SByte => AsSByte(),
        SaveValueKind.Char => AsChar(),
        SaveValueKind.Short => AsShort(),
        SaveValueKind.UShort => AsUShort(),
        SaveValueKind.Int => AsInt(),
        SaveValueKind.UInt => AsUInt(),
        SaveValueKind.Long => AsLong(),
        SaveValueKind.ULong => AsULong(),
        SaveValueKind.Float => AsFloat(),
        SaveValueKind.Double => AsDouble(),
        _ => throw new InvalidOperationException($"{Kind} is not a scalar.")
    };

    internal static int WidthOf(SaveValueKind kind) => kind switch
    {
        SaveValueKind.Bool or SaveValueKind.Byte or SaveValueKind.SByte => 1,
        SaveValueKind.Char or SaveValueKind.Short or SaveValueKind.UShort => 2,
        SaveValueKind.Int or SaveValueKind.UInt or SaveValueKind.Float => 4,
        SaveValueKind.Long or SaveValueKind.ULong or SaveValueKind.Double => 8,
        _ => throw new ArgumentException($"{kind} is not a fixed-width scalar.", nameof(kind))
    };

    private SaveScalar Read(SaveValueKind expected)
    {
        if (Kind != expected)
        {
            throw new InvalidOperationException($"Value is {Kind}, not {expected}.");
        }

        return this;
    }

    private static byte[] LittleEndian(byte[] hostOrdered)
    {
        if (!PlatformIsLittleEndian)
        {
            Array.Reverse(hostOrdered);
        }

        return hostOrdered;
    }

    private static byte[] HostOrder(byte[] littleEndian)
    {
        if (PlatformIsLittleEndian)
        {
            return littleEndian;
        }

        byte[] copy = (byte[])littleEndian.Clone();
        Array.Reverse(copy);
        return copy;
    }
}
