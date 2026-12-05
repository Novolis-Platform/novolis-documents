using Novolis.Documents;
using Novolis.Math.Measure;

namespace Novolis.Documents.Layout;

/// <summary>One-column document paginator (dumb layout — not a constraint engine).</summary>
public static class DocumentPaginator
{
    /// <summary>Builds a page plan for the semantic section model.</summary>
    public static PagePlan Paginate(Document document, ITextMeasurer measurer) =>
        SectionPaginator.Paginate(document, measurer);

    /// <summary>Builds a <see cref="PagePlan"/> for <paramref name="document"/>.</summary>
    public static PagePlan Paginate(PagedDocument document, ITextMeasurer measurer)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(measurer);

        var pages = new List<PageSlice>();
        var level1 = new List<TocEntry>();

        if (document.HasFirstPage)
            pages.AddRange(BuildFirstPages(document, measurer, startNumber: 1));

        var bodyStartNumber = pages.Count + 1;
        var bodyPages = PaginateBody(document, measurer, bodyStartNumber, level1);
        pages.AddRange(bodyPages);

        List<TocEntry> tocEntries = [];
        if (document.IncludeToc)
            tocEntries = [.. level1];

        if (document.Last is { } last && (last.Lines.Count > 0 || last.Blocks.Count > 0 || !string.IsNullOrWhiteSpace(last.Title)))
            pages.AddRange(BuildLastPages(document, measurer, last, pages.Count + 1));

        for (var i = 0; i < pages.Count; i++)
        {
            var p = pages[i];
            if (p.Number != i + 1)
            {
                pages[i] = new PageSlice
                {
                    Kind = p.Kind,
                    Number = i + 1,
                    Blocks = p.Blocks,
                    ShowHeader = p.ShowHeader,
                    ShowFooter = p.ShowFooter,
                    ChapterTitle = p.ChapterTitle,
                };
            }
        }

        return new PagePlan { Pages = pages, TocEntries = tocEntries };
    }

    static List<PageSlice> BuildFirstPages(PagedDocument document, ITextMeasurer measurer, int startNumber)
    {
        var meta = document.Meta;
        var first = document.First;
        var flow = new List<IBlock>
        {
            new HeadingBlock { Level = 1, Text = first?.Title ?? meta.Title },
        };

        void AddLine(string? text)
        {
            if (!string.IsNullOrWhiteSpace(text))
                flow.Add(new ParagraphBlock { Text = text });
        }

        AddLine(first?.Subtitle ?? meta.Subtitle);
        AddLine(first?.Series ?? meta.Series);
        AddLine(first?.Author ?? meta.Author);
        AddLine(meta.Contributors);
        AddLine(meta.Publisher);
        if (meta.Date is { } date)
            AddLine(date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        if (!string.IsNullOrWhiteSpace(meta.Version))
            AddLine($"Version {meta.Version}");
        AddLine(meta.Identifier);
        AddLine(first?.Rights ?? meta.Rights);

        if (first is not null)
        {
            foreach (var line in first.Lines)
                AddLine(line);
            flow.AddRange(first.Blocks);
        }

        return PaginateRegion(document, measurer, flow, PageKind.Cover, startNumber);
    }

    static List<PageSlice> BuildLastPages(
        PagedDocument document,
        ITextMeasurer measurer,
        LastPage last,
        int startNumber)
    {
        var flow = new List<IBlock>();
        if (!string.IsNullOrWhiteSpace(last.Title))
            flow.Add(new HeadingBlock { Level = 2, Text = last.Title });
        foreach (var line in last.Lines)
            flow.Add(new ParagraphBlock { Text = line });
        flow.AddRange(last.Blocks);
        return PaginateRegion(document, measurer, flow, PageKind.Last, startNumber);
    }

    /// <summary>
    /// Paginates First/Last (or similar) flow. One page when content fits; continues when it overflows.
    /// </summary>
    static List<PageSlice> PaginateRegion(
        PagedDocument document,
        ITextMeasurer measurer,
        IReadOnlyList<IBlock> flow,
        PageKind kind,
        int startNumber)
    {
        var contentHeight = ContentHeight(document);
        var width = ContentWidth(document);
        var state = new PagedRegionPagination(
            document, measurer, kind, startNumber, contentHeight, width);
        foreach (var block in flow)
            state.PlaceBlock(block);
        state.Flush();
        if (state.Pages.Count == 0)
        {
            var (showHeader, showFooter) = ResolveBands(document, kind);
            state.Pages.Add(new PageSlice
            {
                Kind = kind,
                Number = startNumber,
                Blocks = [],
                ShowHeader = showHeader,
                ShowFooter = showFooter,
            });
        }

        return state.Pages;
    }

    static List<PageSlice> PaginateBody(
        PagedDocument document,
        ITextMeasurer measurer,
        int startNumber,
        List<TocEntry> level1)
    {
        var state = new PagedBodyPagination(
            document,
            measurer,
            startNumber,
            ContentHeight(document),
            ContentWidth(document));
        foreach (var block in document.Body)
            state.PlaceBlock(block, level1);
        state.Flush();
        return state.Pages;
    }

    internal static int ColumnCount(TableBlock table)
    {
        var n = table.Headers.Count;
        foreach (var row in table.Rows)
            n = System.Math.Max(n, row.Count);
        return n;
    }

    internal static float MeasureTableRow(
        IReadOnlyList<string> cells,
        int columns,
        float[] colWidths,
        float padding,
        TextStyle style,
        ITextMeasurer measurer)
    {
        float max = style.FontSizePt * style.LineHeight;
        for (var c = 0; c < columns; c++)
        {
            var text = c < cells.Count ? cells[c] : string.Empty;
            var textWidth = System.Math.Max(8f, colWidths[c] - padding * 2f);
            var h = measurer.MeasureHeight(text, textWidth, style);
            if (h > max)
                max = h;
        }

        return max + padding * 2f;
    }

    static float MeasureTextBox(TextBoxBlock box, Typography typography, ITextMeasurer measurer, float width)
    {
        var family = box.UseMonospaceFont ? typography.CodeFontFamily : typography.BodyFontFamily;
        var style = new TextStyle(family, box.FontSizePt, box.LineHeight);
        var textWidth = System.Math.Max(8f, width - box.PaddingPt * 2f);
        var lineStep = System.Math.Max(1f, box.FontSizePt * box.LineHeight) + box.LineGapPt;
        float total = box.PaddingPt * 2f;
        if (box.Lines.Count == 0)
            return total + lineStep;
        foreach (var line in box.Lines)
            total += System.Math.Max(lineStep, measurer.MeasureHeight(line, textWidth, style) + box.LineGapPt);
        return total;
    }

    static float MeasureCode(CodeBlock code)
    {
        var lines = code.ResolveLines();
        var lineStep = System.Math.Max(1f, code.FontSizePt * code.LineHeight);
        return code.PaddingPt * 2f + System.Math.Max(1, lines.Count) * lineStep;
    }

    internal static float MeasureBlock(IBlock block, PagedDocument document, ITextMeasurer measurer, float width)
    {
        return block switch
        {
            HeadingBlock h => measurer.MeasureHeight(h.Text, width, HeadingStyle(document.Typography, h.Level)),
            ParagraphBlock p => measurer.MeasureHeight(p.Text, width, BodyStyle(document.Typography)),
            TableBlock t => MeasureTable(t, document, measurer, width),
            TextBoxBlock box => MeasureTextBox(box, document.Typography, measurer, width),
            CodeBlock code => MeasureCode(code),
            ImageBlock image => System.Math.Max(0f, image.HeightPt),
            ColumnsBlock columns => MeasureColumns(columns, document, measurer, width),
            SceneBreakBlock s => measurer.MeasureHeight(s.Ornament, width,
                new TextStyle(document.Typography.BodyFontFamily, document.Typography.SceneBreakSizePt, 1f)),
            LineBreakBlock => document.Typography.BodyFontSizePt * document.Typography.LineHeight,
            PageBreakBlock or BlankPageBlock => 0f,
            _ => document.Typography.ParagraphSpacingPt,
        };
    }

    static float MeasureColumns(ColumnsBlock columns, PagedDocument document, ITextMeasurer measurer, float width)
    {
        if (columns.Columns.Count == 0)
            return 0f;

        var gap = System.Math.Max(0f, columns.GapPt);
        var usable = System.Math.Max(0f, width - gap * (columns.Columns.Count - 1));
        var colWidths = DocumentFractionWidths.Resolve(columns.Fractions, columns.Columns.Count, usable);
        float max = 0f;
        for (var i = 0; i < columns.Columns.Count; i++)
            max = System.Math.Max(max, MeasureColumnStack(columns.Columns[i], colWidths[i], document, measurer));
        return max;
    }

    static float MeasureColumnStack(
        IReadOnlyList<IBlock> stack,
        float columnWidth,
        PagedDocument document,
        ITextMeasurer measurer)
    {
        float height = 0f;
        foreach (var child in stack)
        {
            height += MeasureBlock(child, document, measurer, columnWidth);
            height += child is HeadingBlock heading
                ? (heading.Level == 1
                    ? document.Typography.AfterLevel1SpacingPt
                    : document.Typography.AfterHeadingSpacingPt)
                : document.Typography.ParagraphSpacingPt;
        }

        return height;
    }

    static float MeasureTable(TableBlock table, PagedDocument document, ITextMeasurer measurer, float width)
    {
        var columns = ColumnCount(table);
        if (columns == 0)
            return 0f;
        var padding = document.Typography.TableCellPaddingPt;
        var style = TableStyle(document.Typography);
        var colWidths = DocumentFractionWidths.Resolve(table.ColumnWidths, columns, width);
        float total = 0f;
        if (table.ShowHeader && table.Headers.Count > 0)
            total += MeasureTableRow(table.Headers, columns, colWidths, padding, style, measurer);
        foreach (var row in table.Rows)
            total += MeasureTableRow(row, columns, colWidths, padding, style, measurer);
        return total;
    }

    internal static (bool ShowHeader, bool ShowFooter) ResolveBands(PagedDocument document, PageKind kind)
    {
        var header = document.Header;
        var footer = document.Footer;
        var showHeader = header is not null && kind switch
        {
            PageKind.Cover => header.IncludeFirstPage,
            PageKind.Toc => header.IncludeToc,
            PageKind.Last => header.IncludeLastPage,
            _ => header.IncludeBody,
        };
        var showFooter = footer is not null && kind switch
        {
            PageKind.Cover => footer.IncludeFirstPage,
            PageKind.Toc => footer.IncludeToc,
            PageKind.Last => footer.IncludeLastPage,
            _ => footer.IncludeBody,
        };
        return (showHeader, showFooter);
    }

    static float ContentWidth(PagedDocument document) =>
        document.Setup.Trim.Width.Points - document.Setup.Margin.Horizontal.Points;

    static float ContentHeight(PagedDocument document)
    {
        var bands = document.Setup.HeaderBand.Points + document.Setup.FooterBand.Points;
        return document.Setup.Trim.Height.Points - document.Setup.Margin.Vertical.Points - bands;
    }

    internal static TextStyle BodyStyle(Typography t) =>
        new(t.BodyFontFamily, t.BodyFontSizePt, t.LineHeight);

    internal static TextStyle TableStyle(Typography t) =>
        new(t.BodyFontFamily, t.EffectiveTableFontSizePt, t.LineHeight);

    internal static TextStyle HeadingStyle(Typography t, int level) =>
        level switch
        {
            1 => new TextStyle(t.BodyFontFamily, t.H1SizePt, t.LineHeight, Bold: true),
            2 => new TextStyle(t.BodyFontFamily, t.H2SizePt, t.LineHeight, Bold: true),
            3 => new TextStyle(t.BodyFontFamily, t.H3SizePt, t.LineHeight, Bold: true),
            _ => new TextStyle(t.BodyFontFamily, t.H4SizePt, t.LineHeight, Bold: true),
        };
}
