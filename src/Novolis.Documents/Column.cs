using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>One column inside a columns section.</summary>
public sealed class Column : IContainer
{
    /// <summary>Creates a column.</summary>
    public Column(IEnumerable<IContent> contents, ColumnWidth? width = null)
    {
        ArgumentNullException.ThrowIfNull(contents);
        Contents = contents.ToArray();
        Width = width ?? new ColumnWidth.Weight(1f);
    }

    /// <summary>Creates an empty weighted column.</summary>
    public Column(ColumnWidth? width = null)
        : this(Array.Empty<IContent>(), width)
    {
    }

    /// <inheritdoc />
    public IReadOnlyList<IContent> Contents { get; }

    /// <summary>Width policy.</summary>
    public ColumnWidth Width { get; }
}
