using System;
using System.Collections.Generic;

namespace PhoenixPointSaveKit;

/// <summary>
/// The save's interned key names. Member keys and <see cref="Values.SaveStringRef"/> values index into this table.
/// </summary>
/// <remarks>
/// The table is stored at the end of the file. Indices are assigned in first-seen order and must remain stable,
/// so entries are only ever appended, never removed or reordered.
/// </remarks>
public sealed class SaveKeyTable
{
    private readonly List<string> _names;
    private readonly Dictionary<string, int> _index;

    /// <summary>Creates an empty key table.</summary>
    public SaveKeyTable()
    {
        _names = [];
        _index = [];
    }

    /// <summary>Creates a key table from an ordered list of names.</summary>
    /// <param name="names">The names, in index order.</param>
    public SaveKeyTable(IEnumerable<string> names)
    {
        _names = [];
        _index = [];
        foreach (string name in names)
        {
            GetOrAdd(name);
        }
    }

    /// <summary>Gets the number of entries.</summary>
    public int Count => _names.Count;

    /// <summary>Gets the names in index order.</summary>
    public IReadOnlyList<string> Names => _names;

    /// <summary>Resolves a key-table index to its name.</summary>
    /// <param name="id">The zero-based index.</param>
    public string Name(int id)
    {
        if (id < 0 || id >= _names.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(id), id, $"Key id is outside the table (count {_names.Count}).");
        }

        return _names[id];
    }

    /// <summary>Gets the index of an existing name.</summary>
    /// <param name="name">The name to look up.</param>
    /// <exception cref="KeyNotFoundException">The name is not in the table.</exception>
    public int Id(string name) =>
        _index.TryGetValue(name, out int id) ? id : throw new KeyNotFoundException($"Key '{name}' is not in the table.");

    /// <summary>Returns the index of a name, appending it to the table if it is not already present.</summary>
    /// <param name="name">The name. Must not be <c>null</c>.</param>
    public int GetOrAdd(string name)
    {
        if (name is null)
        {
            throw new ArgumentNullException(nameof(name));
        }

        if (_index.TryGetValue(name, out int id))
        {
            return id;
        }

        id = _names.Count;
        _names.Add(name);
        _index[name] = id;
        return id;
    }
}
