using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>A non-fragmentable table row.</summary>
public sealed class TableRow
{
    /// <summary>Creates a row.</summary>
    public TableRow(IEnumerable<TableCell> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        Cells = cells.ToArray();
    }

    /// <summary>Creates a row from semantic cells.</summary>
    public TableRow(params TableCell[] cells)
        : this((IEnumerable<TableCell>)cells)
    {
    }

    /// <summary>Creates a row from text cells.</summary>
    public TableRow(params string[] cells)
        : this(cells.Select(static cell => new TableCell(cell)))
    {
    }

    /// <summary>Cells in column order.</summary>
    public IReadOnlyList<TableCell> Cells { get; }
}
