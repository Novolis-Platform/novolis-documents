using System.Globalization;
using Novolis.Documents;

namespace Novolis.Documents.Layout;

/// <summary>
/// Paginates a semantic document into explicit renderer-independent fragments.
/// </summary>
public static class SectionPaginator
{
    /// <summary>Builds a page plan using the supplied deterministic text measurer.</summary>
    public static PagePlan Paginate(Document document, ITextMeasurer measurer)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(measurer);

        var (width, height) = SectionPaginateBootstrap.RequirePageBodyArea(document);
        var pages = new List<PageSlice>();
        var outline = new List<TocEntry>();
        var failures = new List<LayoutFailure>();
        SectionPaginateBootstrap.PaginateDocumentRegions(document, width, height, measurer, pages, outline, failures);
        SectionPaginateBootstrap.ApplyHeaderFooterBands(document, pages);
        if (failures.Count > 0)
            throw new LayoutFailures(failures);

        return new PagePlan
        {
            Pages = pages,
            TocEntries = document.IncludeToc ? outline : [],
        };
    }

    internal static void PaginateRegion(
        Document document,
        IReadOnlyList<ISection> sourceSections,
        PageKind kind,
        float width,
        float pageHeight,
        ITextMeasurer measurer,
        List<PageSlice> pages,
        List<TocEntry> outline,
        List<LayoutFailure> failures)
    {
        new SectionRegionPaginator(
            document, kind, width, pageHeight, measurer, pages, outline, failures)
            .Run(sourceSections);
    }

    internal static ContentOrigin? GetOrigin(ISection section) => section switch
    {
        Section flow => flow.Origin,
        Box box => box.Origin,
        TableSection table => table.Origin,
        ColumnsSection columns => columns.Origin,
        _ => null,
    };

    internal static SectionLayoutResult LayoutSection(
        Document document,
        ISection section,
        float width,
        float remainingHeight,
        float pageHeight,
        ITextMeasurer measurer,
        bool continuation)
    {
        var layout = GetLayout(section);
        var before = continuation ? 0f : System.Math.Max(0f, layout.SpaceBefore);
        var after = System.Math.Max(0f, layout.SpaceAfter);
        var available = remainingHeight - before;
        if (available <= 0f)
            return new SectionLayoutResult.NeedsNewPage();

        return section switch
        {
            Section flow => SectionFlowLayout.LayoutFlow(
                document,
                flow,
                width,
                available,
                pageHeight,
                measurer,
                before,
                after),
            ColumnsSection columns => LayoutColumns(
                document,
                columns,
                width,
                available,
                pageHeight,
                measurer,
                before),
            TableSection table => SectionTableLayout.LayoutTable(
                document,
                table,
                width,
                available,
                pageHeight,
                measurer,
                continuation,
                before),
            Box box => LayoutBox(
                document,
                box,
                width,
                available,
                pageHeight,
                measurer,
                before),
            _ => new SectionLayoutResult.Impossible(new LayoutFailure(
                LayoutFailureKind.UnsupportedContent,
                $"No section layout exists for {section.GetType().FullName}.",
                section.GetType(),
                width,
                available)),
        };
    }

    static SectionLayoutResult LayoutColumns(
        Document document,
        ColumnsSection section,
        float width,
        float availableHeight,
        float pageHeight,
        ITextMeasurer measurer,
        float before)
    {
        var widths = ResolveWidths(
            section.Columns.Select(static column => column.Width).ToArray(),
            section.Columns.Select(static column => column.Contents).ToArray(),
            width,
            section.GapPt,
            document,
            measurer);
        if (widths is null)
        {
            return new SectionLayoutResult.Impossible(new LayoutFailure(
                LayoutFailureKind.InvalidColumnConfiguration,
                $"Column widths for {section.GetType().Name} cannot be resolved.",
                section.GetType(),
                width,
                availableHeight));
        }

        var height = 0f;
        for (var i = 0; i < section.Columns.Count; i++)
            height = System.Math.Max(height, MeasureContents(document, section.Columns[i].Contents, widths[i], measurer));
        height += before;
        if (height <= availableHeight)
            return new SectionLayoutResult.Fits(new ColumnsFragment(section, height, widths));
        if (height <= pageHeight)
            return new SectionLayoutResult.NeedsNewPage();
        return new SectionLayoutResult.Impossible(new LayoutFailure(
            LayoutFailureKind.SectionTooLarge,
            $"Columns section measures {height:0.##} points, larger than the usable page body.",
            section.GetType(),
            width,
            pageHeight,
            height,
            origin: section.Origin,
            pageBodyHeightPt: pageHeight,
            remainingHeightPt: availableHeight));
    }

    static SectionLayoutResult LayoutBox(
        Document document,
        Box section,
        float width,
        float availableHeight,
        float pageHeight,
        ITextMeasurer measurer,
        float before)
    {
        var height = MeasureContents(document, section.Contents, width - 12f, measurer) + 12f + before;
        if (height <= availableHeight)
            return new SectionLayoutResult.Fits(new BoxFragment(section, height));
        if (height <= pageHeight)
            return new SectionLayoutResult.NeedsNewPage();
        return new SectionLayoutResult.Impossible(new LayoutFailure(
            LayoutFailureKind.SectionTooLarge,
            $"Box measures {height:0.##} points, larger than the usable page body.",
            section.GetType(),
            width,
            pageHeight,
            height,
            origin: section.Origin,
            pageBodyHeightPt: pageHeight,
            remainingHeightPt: availableHeight));
    }

    internal static float MeasureContents(
        Document document,
        IReadOnlyList<IContent> contents,
        float width,
        ITextMeasurer measurer)
    {
        var total = 0f;
        for (var i = 0; i < contents.Count; i++)
        {
            if (i > 0)
                total += ParagraphSpacing(document);
            total += MeasureContent(document, contents[i], width, measurer);
        }

        return total;
    }

    internal static float MeasureContent(
        Document document,
        IContent content,
        float width,
        ITextMeasurer measurer) =>
        content switch
        {
            Text text => measurer.MeasureHeight(
                text.Value,
                System.Math.Max(8f, width),
                TextStyleFor(document, text.Style)),
            Number number => measurer.MeasureHeight(
                FormatNumber(number),
                System.Math.Max(8f, width),
                TextStyleFor(document, null)),
            Heading heading => measurer.MeasureHeight(
                heading.Value,
                System.Math.Max(8f, width),
                HeadingStyle(document, heading)),
            Image image => image.Sizing.HeightPt,
            Spacer spacer => spacer.HeightPt,
            Rule => 1f,
            KeyValue pair => System.Math.Max(
                measurer.MeasureHeight(
                    pair.Key,
                    System.Math.Max(8f, width * 0.35f),
                    TextStyleFor(document, null)),
                MeasureContent(document, pair.Value, width * 0.65f, measurer)),
            Code code => MeasureCode(document, code, width, measurer),
            TableSection table => MeasureTableContent(document, table, width, measurer),
            ColumnsSection columns => MeasureColumnsContent(document, columns, width, measurer),
            IContainer container => MeasureContents(document, container.Contents, width, measurer),
            _ => throw new LayoutFailure(
                LayoutFailureKind.UnsupportedContent,
                $"No content layout exists for {content.GetType().FullName}.",
                content.GetType(),
                width),
        };

    static float MeasureTableContent(
        Document document,
        TableSection table,
        float width,
        ITextMeasurer measurer)
    {
        var columnWidths = ResolveWidths(
            table.Columns.Select(static column => column.Width).ToArray(),
            TableContentsByColumn(table),
            width,
            0f,
            document,
            measurer,
            table.Options.CellPaddingPt * 2f);
        if (columnWidths is null)
            throw new LayoutFailure(
                LayoutFailureKind.InvalidColumnConfiguration,
                $"Table widths for {table.GetType().Name} cannot be resolved.",
                table.GetType(),
                width);

        var height = table.Layout.SpaceBefore;
        if (table.Options.ShowHeader && table.Options.Header is { } header)
            height += MeasureRow(document, header, columnWidths, table.Options.CellPaddingPt, measurer);
        foreach (var row in table.Rows)
            height += MeasureRow(document, row, columnWidths, table.Options.CellPaddingPt, measurer);
        if (table.Options.Footer is { } footer)
            height += MeasureRow(document, footer, columnWidths, table.Options.CellPaddingPt, measurer);
        return height;
    }

    static float MeasureColumnsContent(
        Document document,
        ColumnsSection section,
        float width,
        ITextMeasurer measurer)
    {
        var widths = ResolveWidths(
            section.Columns.Select(static column => column.Width).ToArray(),
            section.Columns.Select(static column => column.Contents).ToArray(),
            width,
            section.GapPt,
            document,
            measurer);
        if (widths is null)
            throw new LayoutFailure(
                LayoutFailureKind.InvalidColumnConfiguration,
                $"Column widths for {section.GetType().Name} cannot be resolved.",
                section.GetType(),
                width);

        var height = 0f;
        for (var i = 0; i < section.Columns.Count; i++)
            height = System.Math.Max(
                height,
                MeasureContents(document, section.Columns[i].Contents, widths[i], measurer));
        return height;
    }

    static float MeasureCode(
        Document document,
        Code code,
        float width,
        ITextMeasurer measurer)
    {
        var style = CodeTextStyle(document, code);
        return measurer.MeasureHeight(code.Source, System.Math.Max(8f, width - 12f), style) + 12f;
    }

    internal static TextStyle CodeTextStyle(Document document, Code? code = null) =>
        code is not null && DocumentProse.IsFence(code.Language)
            ? new TextStyle(
                document.Typography.BodyFontFamily,
                document.Typography.BodyFontSizePt,
                1.35f)
            : new TextStyle(
                document.Typography.CodeFontFamily,
                System.Math.Max(6f, document.Typography.BodyFontSizePt - 2f),
                1.25f);

    internal static float MeasureRow(
        Document document,
        TableRow row,
        IReadOnlyList<float> widths,
        float padding,
        ITextMeasurer measurer)
    {
        var height = 0f;
        for (var i = 0; i < widths.Count; i++)
        {
            var cell = i < row.Cells.Count ? row.Cells[i] : new TableCell(string.Empty);
            var cellHeight = MeasureContents(
                document,
                cell.Contents,
                System.Math.Max(8f, widths[i] - padding * 2f),
                measurer);
            height = System.Math.Max(height, cellHeight);
        }

        return System.Math.Max(
            document.Typography.EffectiveTableFontSizePt * document.Typography.LineHeight,
            height) + padding * 2f;
    }

    internal static float[]? ResolveWidths(
        IReadOnlyList<ColumnWidth> policies,
        IReadOnlyList<IReadOnlyList<IContent>> contents,
        float totalWidth,
        float gap,
        Document document,
        ITextMeasurer measurer,
        float autoPaddingPt = 0f) =>
        LayoutColumnWidthResolver.Resolve(
            policies, contents, totalWidth, gap, document, measurer, autoPaddingPt);

    internal static IReadOnlyList<IReadOnlyList<IContent>> TableContentsByColumn(TableSection table)
    {
        var result = new IReadOnlyList<IContent>[table.Columns.Count];
        for (var columnIndex = 0; columnIndex < result.Length; columnIndex++)
        {
            var contents = new List<IContent>();
            if (table.Options.Header is { } header
                && columnIndex < header.Cells.Count)
                contents.AddRange(header.Cells[columnIndex].Contents);
            foreach (var row in table.Rows)
            {
                if (columnIndex < row.Cells.Count)
                    contents.AddRange(row.Cells[columnIndex].Contents);
            }

            if (table.Options.Footer is { } footer
                && columnIndex < footer.Cells.Count)
                contents.AddRange(footer.Cells[columnIndex].Contents);
            result[columnIndex] = contents;
        }

        return result;
    }

    internal static float MeasureNaturalWidth(
        Document document,
        IContent content,
        ITextMeasurer measurer) =>
        content switch
        {
            Text text => measurer.MeasureWidth(
                text.Value,
                TextStyleFor(document, text.Style)),
            Number number => measurer.MeasureWidth(
                FormatNumber(number),
                TextStyleFor(document, null)),
            Heading heading => measurer.MeasureWidth(
                heading.Value,
                HeadingStyle(document, heading)),
            Image image => image.Sizing.WidthPt,
            Spacer => 0f,
            Rule => 0f,
            KeyValue pair => measurer.MeasureWidth(
                pair.Key,
                TextStyleFor(document, null))
                + MeasureNaturalWidth(document, pair.Value, measurer),
            Code code => measurer.MeasureWidth(
                code.Source,
                new TextStyle(
                    document.Typography.CodeFontFamily,
                    System.Math.Max(6f, document.Typography.BodyFontSizePt - 2f),
                    1.25f)),
            ColumnsSection columns => columns.Columns.Sum(column =>
                MeasureContentsNaturalWidth(document, column.Contents, measurer))
                + columns.GapPt * System.Math.Max(0, columns.Columns.Count - 1),
            IContainer container => MeasureContentsNaturalWidth(document, container.Contents, measurer),
            _ => document.Typography.BodyFontSizePt,
        };

    static float MeasureContentsNaturalWidth(
        Document document,
        IReadOnlyList<IContent> contents,
        ITextMeasurer measurer) =>
        contents.Count == 0
            ? document.Typography.BodyFontSizePt
            : contents.Max(content => MeasureNaturalWidth(document, content, measurer));

    internal static SectionLayout GetLayout(ISection section) => section switch
    {
        Section value => value.Layout,
        ColumnsSection value => value.Layout,
        TableSection value => value.Layout,
        Box value => value.Layout,
        _ => SectionLayout.Default,
    };

    internal static float SpaceAfter(ISection section) => GetLayout(section).SpaceAfter;

    internal static bool ShouldMoveWithNext(
        Document document,
        ISection section,
        ISection next,
        float width,
        float pageHeight,
        float usedHeight,
        ITextMeasurer measurer)
    {
        var current = MinimumSectionHeight(document, section, width, measurer)
            + System.Math.Max(0f, GetLayout(section).SpaceAfter);
        var following = MinimumSectionHeight(document, next, width, measurer);
        var required = current + following;
        var remaining = pageHeight - usedHeight;
        return required <= pageHeight && required > remaining;
    }

    static float MinimumSectionHeight(
        Document document,
        ISection section,
        float width,
        ITextMeasurer measurer)
    {
        var layout = GetLayout(section);
        var before = System.Math.Max(0f, layout.SpaceBefore);
        return section switch
        {
            PageBreakSection => 0f,
            Section flow when flow.Contents.Count == 0 => before,
            Section flow => before + MeasureContent(document, flow.Contents[0], width, measurer),
            ColumnsSection columns => before
                + MeasureColumnsContent(document, columns, width, measurer),
            TableSection table => before + MinimumTableHeight(document, table, width, measurer),
            Box box => before + MeasureContents(document, box.Contents, width - 12f, measurer) + 12f,
            _ => before,
        };
    }

    static float MinimumTableHeight(
        Document document,
        TableSection table,
        float width,
        ITextMeasurer measurer)
    {
        var columnWidths = ResolveWidths(
            table.Columns.Select(static column => column.Width).ToArray(),
            TableContentsByColumn(table),
            width,
            0f,
            document,
            measurer,
            table.Options.CellPaddingPt * 2f);
        if (columnWidths is null)
            throw new LayoutFailure(
                LayoutFailureKind.InvalidColumnConfiguration,
                $"Table widths for {table.GetType().Name} cannot be resolved.",
                table.GetType(),
                width);

        var height = 0f;
        if (table.Options.ShowHeader && table.Options.Header is { } header)
            height += MeasureRow(document, header, columnWidths, table.Options.CellPaddingPt, measurer);
        if (table.Rows.Count > 0)
            height += MeasureRow(document, table.Rows[0], columnWidths, table.Options.CellPaddingPt, measurer);
        return height;
    }

    internal static float ParagraphSpacing(Document document) => System.Math.Max(0f, document.Typography.ParagraphSpacingPt);

    internal static TextStyle TextStyleFor(Document document, ContentStyle? style) =>
        new(
            style?.FontFamily ?? document.Typography.BodyFontFamily,
            System.Math.Max(1f, style?.FontSizePt ?? document.Typography.BodyFontSizePt),
            document.Typography.LineHeight,
            style?.Bold ?? false);

    static TextStyle HeadingStyle(Document document, Heading heading) =>
        new(
            heading.Style?.FontFamily ?? document.Typography.BodyFontFamily,
            heading.Style?.FontSizePt ?? heading.Level switch
            {
                1 => document.Typography.H1SizePt,
                2 => document.Typography.H2SizePt,
                3 => document.Typography.H3SizePt,
                _ => document.Typography.H4SizePt,
            },
            document.Typography.LineHeight,
            true);

    static string FormatNumber(Number number)
    {
        var culture = CultureInfo.InvariantCulture;
        var format = number.Format;
        var decimals = format.DecimalPlaces;
        var pattern = decimals is { } count
            ? $"N{count}"
            : "N";
        var value = format.Style == NumberStyle.Percentage ? number.Value * 100m : number.Value;
        var result = value.ToString(pattern, culture);
        if (format.Style == NumberStyle.Percentage)
            result += " %";
        if (format.Style == NumberStyle.Currency && !string.IsNullOrWhiteSpace(format.CurrencyCode))
            result += $" {format.CurrencyCode}";
        return result;
    }

    internal static void Place(
        PageSlice page,
        SectionFragment fragment,
        float y,
        List<TocEntry> outline)
    {
        page.Fragments = [.. page.Fragments, new PlacedFragment(fragment, y, fragment.HeightPt)];
        if (fragment is TableFragment table)
        {
            var legacy = new TableBlock
            {
                Headers = table.Header is { } header
                    ? header.Cells.Select(CellText).ToArray()
                    : [],
                Rows = table.Rows
                    .Select(static row => (IReadOnlyList<string>)row.Cells.Select(CellText).ToArray())
                    .ToArray(),
                ShowHeader = table.Header is not null,
                RepeatHeaderOnPageBreak = table.Table.Options.RepeatHeader,
                HeaderBackground = table.Table.Options.HeaderBackground,
                RuleStyle = table.Table.Options.RuleStyle,
            };
            page.Blocks = [.. page.Blocks, new PlacedBlock(legacy, y, fragment.HeightPt)];
        }
        if (fragment is FlowFragment flow)
            CollectOutline(page, flow, outline);
    }

    static void CollectOutline(PageSlice page, FlowFragment flow, List<TocEntry> outline)
    {
        foreach (var heading in flow.Contents.OfType<Heading>())
        {
            var level = System.Math.Clamp(heading.Level, 1, 6);
            if (heading.InOutline)
                outline.Add(new TocEntry(heading.Value, page.Number, level));
            if (level == 1)
                page.ChapterTitle = heading.Value;
        }
    }

    static string CellText(TableCell cell) => string.Join(
        " ",
        cell.Contents.Select(static content => content switch
        {
            Text text => text.Value,
            Number number => number.Value.ToString(CultureInfo.InvariantCulture),
            Heading heading => heading.Value,
            _ => string.Empty,
        }).Where(static value => !string.IsNullOrEmpty(value)));

    internal static bool HeaderApplies(Header? header, PageKind kind) => header is not null && kind switch
    {
        PageKind.First => header.IncludeFirstPage,
        PageKind.Last => header.IncludeLastPage,
        PageKind.Toc => header.IncludeToc,
        _ => header.IncludeBody,
    };

    internal static bool FooterApplies(Footer? footer, PageKind kind) => footer is not null && kind switch
    {
        PageKind.First => footer.IncludeFirstPage,
        PageKind.Last => footer.IncludeLastPage,
        PageKind.Toc => footer.IncludeToc,
        _ => footer.IncludeBody,
    };

    internal static PageSlice CreatePage(PageKind kind, int number, string? chapterTitle = null) => new()
    {
        Kind = kind,
        Number = number,
        ShowHeader = kind switch
        {
            PageKind.First => false,
            PageKind.Last => false,
            PageKind.Toc => false,
            _ => true,
        },
        ShowFooter = kind switch
        {
            PageKind.First => false,
            PageKind.Last => false,
            PageKind.Toc => false,
            _ => true,
        },
        Fragments = [],
        Blocks = [],
        ChapterTitle = chapterTitle,
    };
}
