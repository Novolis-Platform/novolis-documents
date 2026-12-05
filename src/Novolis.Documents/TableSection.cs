using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>First-class table section.</summary>
public sealed class TableSection : ISection, IContent
{
    /// <summary>Creates a table section.</summary>
    public TableSection(
        IEnumerable<TableColumn> columns,
        IEnumerable<TableRow> rows,
        TableOptions? options = null,
        SectionLayout? layout = null)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        Columns = columns.ToArray();
        Rows = rows.ToArray();
        Options = options ?? new TableOptions();
        Layout = layout ?? SectionLayout.Default;
    }

    /// <summary>Creates a table from rows and inferred columns.</summary>
    public TableSection(
        IEnumerable<TableRow> rows,
        TableOptions? options = null,
        SectionLayout? layout = null)
        : this(InferColumns(rows), rows, options, layout)
    {
    }

    /// <summary>Column definitions.</summary>
    public IReadOnlyList<TableColumn> Columns { get; }

    /// <summary>Rows in source order.</summary>
    public IReadOnlyList<TableRow> Rows { get; }

    /// <summary>Table styling and pagination options.</summary>
    public TableOptions Options { get; }

    /// <summary>Pagination policy.</summary>
    public SectionLayout Layout { get; }

    /// <summary>Optional source provenance.</summary>
    public ContentOrigin? Origin { get; init; }

    static IReadOnlyList<TableColumn> InferColumns(IEnumerable<TableRow> rows)
    {
        var materialized = rows.ToArray();
        var count = materialized.Select(static row => row.Cells.Count).DefaultIfEmpty().Max();
        return Enumerable.Range(0, count)
            .Select(static _ => new TableColumn(new ColumnWidth.Weight(1f)))
            .ToArray();
    }
}
