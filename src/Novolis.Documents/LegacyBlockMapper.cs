namespace Novolis.Documents;

/// <summary>Converts the legacy block model while callers migrate to sections.</summary>
internal static class LegacyBlockMapper
{
    public static IReadOnlyList<ISection> ToSections(IReadOnlyList<IBlock> blocks) =>
        blocks.SelectMany(ToSections).ToArray();

    public static PageDefinition ToFirstPage(FirstPage page, DocumentMeta meta)
    {
        var sections = new List<ISection>
        {
            new Section([new Heading(page.Title ?? meta.Title, 1)]),
        };

        AddText(sections, page.Subtitle ?? meta.Subtitle);
        AddText(sections, page.Series ?? meta.Series);
        AddText(sections, page.Author ?? meta.Author);
        foreach (var line in page.Lines)
            AddText(sections, line);
        AddText(sections, page.Rights ?? meta.Rights);
        sections.AddRange(ToSections(page.Blocks));
        return new PageDefinition(sections);
    }

    public static PageDefinition ToLastPage(LastPage page)
    {
        var sections = new List<ISection>();
        AddText(sections, page.Title);
        foreach (var line in page.Lines)
            AddText(sections, line);
        sections.AddRange(ToSections(page.Blocks));
        return new PageDefinition(sections);
    }

    static void AddText(List<ISection> sections, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            sections.Add(new Section([new Text(value)]));
    }

    static IEnumerable<ISection> ToSections(IBlock block)
    {
        switch (block)
        {
            case ParagraphBlock paragraph:
                yield return new Section([new Text(paragraph.Text)]);
                yield break;
            case HeadingBlock heading:
                yield return new Section(
                    [new Heading(heading.Text, System.Math.Clamp(heading.Level, 1, 6), InOutline: heading.InOutline)],
                    new SectionLayout { KeepWithNext = true });
                yield break;
            case TableBlock table:
                yield return ToTable(table);
                yield break;
            case ColumnsBlock columns:
                yield return ToColumns(columns);
                yield break;
            case ImageBlock image:
                yield return new Section([ToImage(image)]);
                yield break;
            case CodeBlock code:
                yield return new Section([new Code(string.Join(
                    Environment.NewLine,
                    code.ResolveLines().Select(static line =>
                        string.Concat(line.Spans.Select(static span => span.Text)))))]);
                yield break;
            case TextBoxBlock box:
                yield return new Box(
                    [new Text(string.Join('\n', box.Lines), new ContentStyle { LineHeight = box.LineHeight })]);
                yield break;
            case SceneBreakBlock scene:
                yield return new Section([new Text(scene.Ornament)]);
                yield break;
            case LineBreakBlock:
                yield return new Section([new Spacer(8f)]);
                yield break;
            case PageBreakBlock:
                yield return new PageBreakSection();
                yield break;
            case BlankPageBlock:
                yield return new PageBreakSection();
                yield return new PageBreakSection();
                yield break;
        }
    }

    static Image ToImage(ImageBlock image)
    {
        if (image.Data is { Length: > 0 } data)
            return new Image(data, image.WidthPt, image.HeightPt);
        return new Image(image.Path ?? string.Empty, image.WidthPt, image.HeightPt);
    }

    static TableSection ToTable(TableBlock table)
    {
        var count = table.Headers.Count;
        count = System.Math.Max(count, table.Rows.Select(static row => row.Count).DefaultIfEmpty().Max());
        var columns = Enumerable.Range(0, count)
            .Select(i => new TableColumn(
                new ColumnWidth.Weight(
                    table.ColumnWidths is { Count: > 0 } widths && i < widths.Count
                        ? System.Math.Max(0.01f, widths[i])
                        : 1f),
                table.ColumnAlignments is { Count: > 0 } aligns && i < aligns.Count
                    ? ToAlignment(aligns[i])
                    : HorizontalAlignment.Left))
            .ToArray();
        var rows = table.Rows.Select(row => new TableRow(
            Enumerable.Range(0, count)
                .Select(i => new TableCell(i < row.Count ? row[i] : string.Empty)))).ToArray();
        var header = table.Headers.Count > 0
            ? new TableRow(Enumerable.Range(0, count)
                .Select(i => new TableCell(i < table.Headers.Count ? table.Headers[i] : string.Empty)))
            : null;
        var options = new TableOptions
        {
            Header = header,
            ShowHeader = table.ShowHeader && header is not null,
            RepeatHeader = table.RepeatHeaderOnPageBreak,
            HeaderBackground = table.HeaderBackground,
            RuleStyle = table.RuleStyle,
        };
        return new TableSection(columns, rows, options);
    }

    static ColumnsSection ToColumns(ColumnsBlock columns)
    {
        var result = new List<Column>();
        for (var i = 0; i < columns.Columns.Count; i++)
        {
            var contents = columns.Columns[i]
                .Select(ConvertContent)
                .Where(static content => content is not null)
                .Cast<IContent>()
                .ToArray();
            var width = columns.Fractions is { Count: > 0 } fractions && i < fractions.Count
                ? new ColumnWidth.Weight(System.Math.Max(0.01f, fractions[i]))
                : new ColumnWidth.Weight(1f);
            result.Add(new Column(contents, width));
        }

        return new ColumnsSection(result, columns.GapPt);
    }

    static IContent? ConvertContent(IBlock block) => block switch
    {
        ParagraphBlock paragraph => new Text(paragraph.Text),
        HeadingBlock heading => new Heading(heading.Text, System.Math.Clamp(heading.Level, 1, 6), InOutline: heading.InOutline),
        ImageBlock image => ToImage(image),
        CodeBlock code => new Code(string.Join(
            Environment.NewLine,
            code.ResolveLines().Select(static line => string.Concat(line.Spans.Select(static span => span.Text))))),
        TextBoxBlock box => new Box(
            [new Text(string.Join('\n', box.Lines), new ContentStyle { LineHeight = box.LineHeight })]),
        SceneBreakBlock scene => new Text(scene.Ornament),
        TableBlock table => ToTable(table),
        _ => null,
    };

    static HorizontalAlignment ToAlignment(CellAlign alignment) => alignment switch
    {
        CellAlign.Center => HorizontalAlignment.Center,
        CellAlign.Right => HorizontalAlignment.Right,
        _ => HorizontalAlignment.Left,
    };
}
