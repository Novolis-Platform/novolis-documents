namespace Novolis.Documents;

/// <summary>Builds columns inside one document-flow section.</summary>
public sealed class ColumnsSectionBuilder
{
    readonly List<Column> _columns = [];
    float _gapPt = 12f;
    SectionLayout _layout = new() { KeepTogether = true };

    /// <summary>Sets the inter-column gap.</summary>
    public ColumnsSectionBuilder Gap(float gapPt)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(gapPt);
        _gapPt = gapPt;
        return this;
    }

    /// <summary>Adds a weighted column.</summary>
    public ColumnsSectionBuilder Column(Action<SectionBuilder> configure) =>
        Column(new ColumnWidth.Weight(1f), configure);

    /// <summary>Adds a column with an explicit width policy.</summary>
    public ColumnsSectionBuilder Column(ColumnWidth width, Action<SectionBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(width);
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new SectionBuilder();
        configure(builder);
        var section = builder.Build();
        _columns.Add(new Column(section.Contents, width));
        return this;
    }

    /// <summary>Adds a pre-built column.</summary>
    public ColumnsSectionBuilder Add(Column column)
    {
        ArgumentNullException.ThrowIfNull(column);
        _columns.Add(column);
        return this;
    }

    /// <summary>Sets columns pagination policy.</summary>
    public ColumnsSectionBuilder Layout(SectionLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        _layout = layout;
        return this;
    }

    internal ColumnsSection Build() => new(_columns, _gapPt, _layout);
}
