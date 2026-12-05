using Novolis.Documents;
using Novolis.Math.Measure;

namespace Novolis.Documents.Layout;

internal sealed class PagedBodyPagination
{
    readonly PagedDocument _document;
    readonly ITextMeasurer _measurer;
    readonly float _contentHeight;
    readonly float _width;
    readonly Typography _typography;

    public PagedBodyPagination(
        PagedDocument document,
        ITextMeasurer measurer,
        int startNumber,
        float contentHeight,
        float width)
    {
        _document = document;
        _measurer = measurer;
        _contentHeight = contentHeight;
        _width = width;
        _typography = document.Typography;
        PageNumber = startNumber;
    }

    public List<PageSlice> Pages { get; } = [];
    public List<PlacedBlock> Blocks { get; } = [];
    public float Y;
    public int PageNumber { get; private set; }
    public string? ChapterTitle { get; private set; }

    public void Flush()
    {
        if (Blocks.Count == 0)
            return;
        var (showHeader, showFooter) = DocumentPaginator.ResolveBands(_document, PageKind.Body);
        Pages.Add(new PageSlice
        {
            Kind = PageKind.Body,
            Number = PageNumber,
            Blocks = Blocks.ToList(),
            ShowHeader = showHeader,
            ShowFooter = showFooter,
            ChapterTitle = ChapterTitle,
        });
        PageNumber++;
        Blocks.Clear();
        Y = 0;
    }

    public void PlaceBlock(IBlock block, List<TocEntry> level1)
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
            AddEmptyBodyPage();
            return;
        }

        if (block is HeadingBlock { Level: 1 } h1)
        {
            PlaceHeadingOne(h1, level1);
            return;
        }

        if (block is CoverBlock or TocBlock)
            return;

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

        if (block is ColumnsBlock or ImageBlock or HeadingBlock)
        {
            PlaceMeasuredBlock(block, BlockSpacingAfter(block));
            return;
        }

        PlaceMeasuredBlock(block, _typography.ParagraphSpacingPt);
    }

    void PlaceHeadingOne(HeadingBlock h1, List<TocEntry> level1)
    {
        if (Blocks.Count > 0)
            Flush();
        ChapterTitle = h1.Text;
        if (!string.IsNullOrWhiteSpace(h1.Text))
            level1.Add(new TocEntry(h1.Text.Trim(), PageNumber));
        var style = DocumentPaginator.HeadingStyle(_typography, 1);
        var height = _measurer.MeasureHeight(h1.Text, _width, style);
        Blocks.Add(new PlacedBlock(h1, Y, height));
        Y += height + _typography.AfterLevel1SpacingPt;
    }

    void AddEmptyBodyPage()
    {
        var (showHeader, showFooter) = DocumentPaginator.ResolveBands(_document, PageKind.Body);
        Pages.Add(new PageSlice
        {
            Kind = PageKind.Body,
            Number = PageNumber++,
            Blocks = [],
            ShowHeader = showHeader,
            ShowFooter = showFooter,
            ChapterTitle = ChapterTitle,
        });
    }

    void PlaceMeasuredBlock(IBlock block, float extraSpacing)
    {
        var height = DocumentPaginator.MeasureBlock(block, _document, _measurer, _width);
        if (Y + height > _contentHeight && Blocks.Count > 0)
            Flush();
        Blocks.Add(new PlacedBlock(block, Y, height));
        Y += height + extraSpacing;
    }

    float BlockSpacingAfter(IBlock block) => block switch
    {
        HeadingBlock heading => heading.Level == 1
            ? _typography.AfterLevel1SpacingPt
            : _typography.AfterHeadingSpacingPt,
        _ => _typography.ParagraphSpacingPt,
    };
}