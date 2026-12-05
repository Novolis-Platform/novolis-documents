using Novolis.Documents;
using Novolis.Math.Measure;

namespace Novolis.Documents.Layout;

internal sealed class PagedRegionPagination
{
    readonly PagedDocument _document;
    readonly ITextMeasurer _measurer;
    readonly float _contentHeight;
    readonly float _width;
    readonly PageKind _kind;
    readonly Typography _typography;

    public PagedRegionPagination(
        PagedDocument document,
        ITextMeasurer measurer,
        PageKind kind,
        int startNumber,
        float contentHeight,
        float width)
    {
        _document = document;
        _measurer = measurer;
        _kind = kind;
        _contentHeight = contentHeight;
        _width = width;
        _typography = document.Typography;
        PageNumber = startNumber;
    }

    public List<PageSlice> Pages { get; } = [];
    public List<PlacedBlock> Blocks { get; } = [];
    public float Y;
    public int PageNumber { get; private set; }

    public void Flush()
    {
        if (Blocks.Count == 0)
            return;
        var (showHeader, showFooter) = DocumentPaginator.ResolveBands(_document, _kind);
        Pages.Add(new PageSlice
        {
            Kind = _kind,
            Number = PageNumber++,
            Blocks = Blocks.ToList(),
            ShowHeader = showHeader,
            ShowFooter = showFooter,
        });
        Blocks.Clear();
        Y = 0;
    }

    public void PlaceBlock(IBlock block)
    {
        if (block is PageBreakBlock)
        {
            Flush();
            return;
        }

        if (block is LineBreakBlock lineBreak)
        {
            PlaceMeasuredBlock(lineBreak, extraSpacing: 0f);
            return;
        }

        if (block is BlankPageBlock)
        {
            Flush();
            AddEmptyPage();
            return;
        }

        if (block is ParagraphBlock paragraph)
        {
            DocumentBlockPlacement.PlaceParagraph(
                paragraph, _document, _measurer, _width, _contentHeight,
                ref Y, Blocks, Flush);
            return;
        }

        if (block is TableBlock table)
        {
            DocumentTablePlacement.PlaceTable(
                table, _document, _measurer, _width, _contentHeight,
                ref Y, Blocks, Flush);
            return;
        }

        if (block is TextBoxBlock textBox)
        {
            DocumentBlockPlacement.PlaceTextBox(
                textBox, _document, _measurer, _width, _contentHeight,
                ref Y, Blocks, Flush);
            return;
        }

        if (block is CodeBlock code)
        {
            DocumentBlockPlacement.PlaceCode(
                code, _document, _measurer, _width, _contentHeight,
                ref Y, Blocks, Flush);
            return;
        }

        if (block is HeadingBlock heading)
        {
            PlaceHeading(heading);
            return;
        }

        PlaceMeasuredBlock(block, _typography.ParagraphSpacingPt);
    }

    void PlaceHeading(HeadingBlock heading)
    {
        var height = DocumentPaginator.MeasureBlock(heading, _document, _measurer, _width);
        if (Y + height > _contentHeight && Blocks.Count > 0)
            Flush();
        Blocks.Add(new PlacedBlock(heading, Y, height));
        Y += height + (heading.Level == 1
            ? _typography.AfterLevel1SpacingPt
            : _typography.AfterHeadingSpacingPt);
    }

    void AddEmptyPage()
    {
        var (showHeader, showFooter) = DocumentPaginator.ResolveBands(_document, _kind);
        Pages.Add(new PageSlice
        {
            Kind = _kind,
            Number = PageNumber++,
            Blocks = [],
            ShowHeader = showHeader,
            ShowFooter = showFooter,
        });
    }

    void PlaceMeasuredBlock(IBlock block, float extraSpacing)
    {
        var height = DocumentPaginator.MeasureBlock(block, _document, _measurer, _width);
        if (Y + height > _contentHeight && Blocks.Count > 0)
            Flush();
        Blocks.Add(new PlacedBlock(block, Y, height));
        Y += extraSpacing == 0f ? height : height + extraSpacing;
    }
}