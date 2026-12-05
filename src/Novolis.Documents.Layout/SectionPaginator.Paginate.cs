using Novolis.Documents;

namespace Novolis.Documents.Layout;

internal static class SectionPaginateBootstrap
{
    internal static (float Width, float Height) RequirePageBodyArea(Document document)
    {
        var width = document.Setup.Trim.Width.Points - document.Setup.Margin.Horizontal.Points;
        var height = document.Setup.Trim.Height.Points
            - document.Setup.Margin.Vertical.Points
            - document.Setup.HeaderBand.Points
            - document.Setup.FooterBand.Points;
        if (width <= 0f || height <= 0f)
        {
            throw new LayoutFailure(
                LayoutFailureKind.NoUsablePageArea,
                $"The page has no usable content area ({width:0.##} × {height:0.##} points).",
                availableWidthPt: width,
                availableHeightPt: height,
                pageBodyHeightPt: height,
                remainingHeightPt: height);
        }

        return (width, height);
    }

    internal static void ApplyHeaderFooterBands(Document document, IReadOnlyList<PageSlice> pages)
    {
        foreach (var page in pages)
        {
            page.ShowHeader = SectionPaginator.HeaderApplies(document.Header, page.Kind);
            page.ShowFooter = SectionPaginator.FooterApplies(document.Footer, page.Kind);
        }
    }

    internal static void PaginateDocumentRegions(
        Document document,
        float width,
        float height,
        ITextMeasurer measurer,
        List<PageSlice> pages,
        List<TocEntry> outline,
        List<LayoutFailure> failures)
    {
        if (document.FirstPage is { Sections.Count: > 0 } first)
            SectionPaginator.PaginateRegion(document, first.Sections, PageKind.First, width, height, measurer, pages, outline, failures);

        var bodySections = document.Sections;
        if (bodySections.Count > 0)
            SectionPaginator.PaginateRegion(document, bodySections, PageKind.Body, width, height, measurer, pages, outline, failures);
        else if (pages.Count == 0 && document.LastPage is null)
            pages.Add(SectionPaginator.CreatePage(PageKind.Body, 1));

        if (document.LastPage is { Sections.Count: > 0 } last)
            SectionPaginator.PaginateRegion(document, last.Sections, PageKind.Last, width, height, measurer, pages, outline, failures);

        if (pages.Count == 0)
            pages.Add(SectionPaginator.CreatePage(PageKind.Body, 1));
    }
}