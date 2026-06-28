using System;

namespace PhoenixPointSaveKit.Values;

/// <summary>
/// An inline UTF-8 string value.
/// </summary>
public sealed class SaveString : SaveValue
{
    /// <summary>Creates a string value.</summary>
    /// <param name="value">The string contents. Must not be <c>null</c>.</param>
    public SaveString(string value) => Value = value ?? throw new ArgumentNullException(nameof(value));

    /// <inheritdoc />
    public override SaveValueKind Kind => SaveValueKind.String;

    /// <summary>Gets or sets the string contents.</summary>
    public string Value { get; set; }
}
