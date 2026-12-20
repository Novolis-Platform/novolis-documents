namespace Novolis.Documents;

/// <summary>Builds one vertical section from semantic content.</summary>
public sealed class SectionBuilder
{
    readonly List<IContent> _contents = [];
    SectionLayout _layout = SectionLayout.Default;

    /// <summary>Adds arbitrary content.</summary>
    public SectionBuilder Add(IContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        _contents.Add(content);
        return this;
    }

    /// <summary>Adds text.</summary>
    public SectionBuilder Text(string value, ContentStyle? style = null) =>
        Add(new Text(value, style));

    /// <summary>Adds a paragraph.</summary>
    public SectionBuilder Paragraph(string value) => Text(value);

    /// <summary>Adds a heading.</summary>
    public SectionBuilder Heading(string value, int level = 1) =>
        Add(new Heading(value, level));

    /// <summary>Adds a level-one heading.</summary>
    public SectionBuilder H1(string value) => Heading(value, 1);

    /// <summary>Adds a level-two heading.</summary>
    public SectionBuilder H2(string value) => Heading(value, 2);

    /// <summary>Adds a level-three heading.</summary>
    public SectionBuilder H3(string value) => Heading(value, 3);

    /// <summary>Adds a level-four heading.</summary>
    public SectionBuilder H4(string value) => Heading(value, 4);

    /// <summary>Adds a level-five heading.</summary>
    public SectionBuilder H5(string value) => Heading(value, 5);

    /// <summary>Adds a level-six heading.</summary>
    public SectionBuilder H6(string value) => Heading(value, 6);

    /// <summary>Adds a semantic number.</summary>
    public SectionBuilder Number(decimal value, NumberFormat? format = null) =>
        Add(new Number(value, format ?? NumberFormat.Decimal()));

    /// <summary>Adds a fixed-size image.</summary>
    public SectionBuilder Image(string path, float widthPt, float heightPt) =>
        Add(new Image(path, widthPt, heightPt));

    /// <summary>Adds a fixed-size byte-backed image.</summary>
    public SectionBuilder Image(byte[] data, float widthPt, float heightPt, bool svg = false) =>
        Add(new Image(data, widthPt, heightPt, svg));

    /// <summary>Adds a horizontal rule.</summary>
    public SectionBuilder Rule() => Add(new Rule());

    /// <summary>Adds vertical space.</summary>
    public SectionBuilder Spacer(float heightPt) => Add(new Spacer(heightPt));

    /// <summary>Adds a key/value pair.</summary>
    public SectionBuilder KeyValue(string key, string value) =>
        Add(new KeyValue(key, value));

    /// <summary>Adds a numeric key/value pair.</summary>
    public SectionBuilder KeyValue(string key, Number value) =>
        Add(new KeyValue(key, value));

    /// <summary>Adds code content.</summary>
    public SectionBuilder Code(string source, string? language = null) =>
        Add(new Code(source, language));

    /// <summary>Adds a nested horizontal composition.</summary>
    public SectionBuilder Columns(Action<ColumnsSectionBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new ColumnsSectionBuilder();
        configure(builder);
        return Add(builder.Build());
    }

    /// <summary>Sets section pagination policy.</summary>
    public SectionBuilder Layout(SectionLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        _layout = layout;
        return this;
    }

    /// <summary>Marks this section as keep-together.</summary>
    public SectionBuilder KeepTogether(bool enabled = true) =>
        Layout(_layout with { KeepTogether = enabled });

    /// <summary>Marks this section as keep-with-next.</summary>
    public SectionBuilder KeepWithNext(bool enabled = true) =>
        Layout(_layout with { KeepWithNext = enabled });

    /// <summary>Sets section spacing.</summary>
    public SectionBuilder Spacing(float beforePt, float afterPt = 0f) =>
        Layout(_layout with { SpaceBefore = beforePt, SpaceAfter = afterPt });

    internal Section Build() => new(_contents, _layout);
}
