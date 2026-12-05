using Novolis.Documents;

namespace Novolis.Documents.Layout;

/// <summary>Fragment of a table section.</summary>
public sealed record TableFragment : SectionFragment
{
    /// <summary>Creates a table fragment.</summary>
    public TableFragment(
        TableSection source,
        IReadOnlyList<TableRow> rows,
        TableRow? header,
        float heightPt,
        bool isContinuation,
        bool hasRepeatedHeader,
        IReadOnlyList<float>? columnWidths = null,
        TableRow? footer = null)
        : base(source, heightPt)
    {
        Rows = rows;
        Header = header;
        IsContinuation = isContinuation;
        HasRepeatedHeader = hasRepeatedHeader;
        ColumnWidths = columnWidths ?? [];
        Footer = footer;
    }

    /// <summary>Source table.</summary>
    public TableSection Table => (TableSection)Source;

    /// <summary>Body rows on this page.</summary>
    public IReadOnlyList<TableRow> Rows { get; }

    /// <summary>Header painted on this fragment.</summary>
    public TableRow? Header { get; }

    /// <summary>Whether this is a continuation fragment.</summary>
    public bool IsContinuation { get; }

    /// <summary>Whether the header is repeated rather than the initial header.</summary>
    public bool HasRepeatedHeader { get; }

    /// <summary>Resolved column widths in points.</summary>
    public IReadOnlyList<float> ColumnWidths { get; }

    /// <summary>Final summary row painted after the last body fragment.</summary>
    public TableRow? Footer { get; }
}
