using System;

namespace PhoenixPointSaveKit.Values;

/// <summary>
/// An inline UTF-8 string value.
/// </summary>
public sealed class SaveString : SaveValue
{
    private string _value;

    /// <summary>Creates a string value.</summary>
    /// <param name="value">The string contents. Must not be <c>null</c>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <c>null</c>.</exception>
    public SaveString(string value) => _value = value ?? throw new ArgumentNullException(nameof(value));

    /// <inheritdoc />
    public override SaveValueKind Kind => SaveValueKind.String;

    /// <summary>Gets or sets the string contents. Never <c>null</c>.</summary>
    /// <exception cref="ArgumentNullException">The value being assigned is <c>null</c>.</exception>
    public string Value
    {
        get => _value;
        set => _value = value ?? throw new ArgumentNullException(nameof(value));
    }
}
