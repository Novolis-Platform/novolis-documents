namespace Novolis.Documents;

/// <summary>Builds a semantic table section.</summary>
public sealed class SemanticTableBuilder
{
    readonly List<TableColumn> _columns = [];
    readonly List<TableRow> _rows = [];
    TableRow? _header;
    TableOptions _options = new();
    SectionLayout _layout = SectionLayout.Default;

    /// <summary>Defines table columns.</summary>
    public SemanticTableBuilder Columns(params TableColumn[] columns)
    {
        ArgumentNullException.ThrowIfNull(columns);
        _columns.Clear();
        _columns.AddRange(columns);
        return this;
    }

    /// <summary>Adds one table column.</summary>
    public SemanticTableBuilder Column(ColumnWidth width, HorizontalAlignment alignment = HorizontalAlignment.Left) =>
        Columns([.. _columns, new TableColumn(width, alignment)]);

    /// <summary>Defines a header row.</summary>
    public SemanticTableBuilder Header(params string[] cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        _header = new TableRow(cells);
        _options = _options with { ShowHeader = cells.Length > 0, Header = _header };
        return this;
    }

    /// <summary>Defines a semantic header row.</summary>
    public SemanticTableBuilder Header(params TableCell[] cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        _header = new TableRow(cells);
        _options = _options with { ShowHeader = cells.Length > 0, Header = _header };
        return this;
    }

    /// <summary>Adds a row of text cells.</summary>
    public SemanticTableBuilder Row(params string[] cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        _rows.Add(new TableRow(cells));
        return this;
    }

    /// <summary>Adds a semantic row.</summary>
    public SemanticTableBuilder Row(params TableCell[] cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        _rows.Add(new TableRow(cells));
        return this;
    }

    /// <summary>Adds several rows.</summary>
    public SemanticTableBuilder Rows(IEnumerable<IEnumerable<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        foreach (var row in rows)
            Row(row.ToArray());
        return this;
    }

    /// <summary>Sets rule styling.</summary>
    public SemanticTableBuilder Rules(TableRuleStyle style)
    {
        _options = _options with { RuleStyle = style };
        return this;
    }

    /// <summary>Enables or disables header fill.</summary>
    public SemanticTableBuilder HeaderBackground(bool enabled = true)
    {
        _options = _options with { HeaderBackground = enabled };
        return this;
    }

    /// <summary>Enables or disables repeated headers.</summary>
    public SemanticTableBuilder RepeatHeaderOnPageBreak(bool enabled = true)
    {
        _options = _options with { RepeatHeader = enabled };
        return this;
    }

    /// <summary>Sets cell padding.</summary>
    public SemanticTableBuilder Padding(float paddingPt)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paddingPt);
        _options = _options with { CellPaddingPt = paddingPt };
        return this;
    }

    /// <summary>Sets table pagination policy.</summary>
    public SemanticTableBuilder Layout(SectionLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        _layout = layout;
        return this;
    }

    /// <summary>Keeps the table together when it fits on an empty page.</summary>
    public SemanticTableBuilder KeepTogether(bool enabled = true) =>
        Layout(_layout with { KeepTogether = enabled });

    internal TableSection Build()
    {
        var columns = _columns.Count > 0
            ? _columns
            : InferColumns(_header, _rows);
        var options = _options with { Header = _header };
        return new TableSection(columns, _rows, options, _layout);
    }

    static IReadOnlyList<TableColumn> InferColumns(TableRow? header, IReadOnlyList<TableRow> rows)
    {
        var count = header?.Cells.Count ?? 0;
        count = System.Math.Max(count, rows.Select(static row => row.Cells.Count).DefaultIfEmpty().Max());
        return Enumerable.Range(0, count)
            .Select(static _ => new TableColumn(new ColumnWidth.Weight(1f)))
            .ToArray();
    }
}
