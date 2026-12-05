using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>A table cell containing local-flow content.</summary>
public sealed class TableCell : IContainer
{
    /// <summary>Creates a cell.</summary>
    public TableCell(IEnumerable<IContent> contents)
    {
        ArgumentNullException.ThrowIfNull(contents);
        Contents = contents.ToArray();
    }

    /// <summary>Creates a text cell.</summary>
    public TableCell(string value)
        : this([new Text(value)])
    {
    }

    /// <summary>Creates a single-content cell.</summary>
    public TableCell(IContent content)
        : this([content])
    {
    }

    /// <inheritdoc />
    public IReadOnlyList<IContent> Contents { get; }
}
