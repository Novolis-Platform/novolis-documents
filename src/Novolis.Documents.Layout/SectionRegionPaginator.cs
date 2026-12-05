using Novolis.Documents;
using Novolis.Math.Measure;

namespace Novolis.Documents.Layout;

internal sealed class SectionRegionPaginator
{
    readonly Document _document;
    readonly PageKind _kind;
    readonly float _width;
    readonly float _pageHeight;
    readonly ITextMeasurer _measurer;
    readonly List<PageSlice> _pages;
    readonly List<TocEntry> _outline;
    readonly List<LayoutFailure> _failures;

    string? _chapterTitle;
    PageSlice _page = null!;
    float _y;

    public SectionRegionPaginator(
        Document document,
        PageKind kind,
        float width,
        float pageHeight,
        ITextMeasurer measurer,
        List<PageSlice> pages,
        List<TocEntry> outline,
        List<LayoutFailure> failures)
    {
        _document = document;
        _kind = kind;
        _width = width;
        _pageHeight = pageHeight;
        _measurer = measurer;
        _pages = pages;
        _outline = outline;
        _failures = failures;
        _page = SectionPaginator.CreatePage(kind, pages.Count + 1, _chapterTitle);
        pages.Add(_page);
    }

    public void Run(IReadOnlyList<ISection> sourceSections)
    {
        var pending = new Queue<ISection>(sourceSections);
        while (pending.Count > 0)
        {
            ISection current = pending.Dequeue();
            if (TryHandlePageBreak(current))
                continue;

            MaybeStartNewPageForKeepWithNext(current, pending);
            while (!LayoutUntilSectionCompletes(ref current))
            {
            }
        }
    }

    bool TryHandlePageBreak(ISection section)
    {
        if (section is not PageBreakSection)
            return false;
        if (_page.Fragments.Count > 0 || _page.Blocks.Count > 0)
            StartNewPage();
        _y = 0f;
        return true;
    }

    void MaybeStartNewPageForKeepWithNext(ISection section, Queue<ISection> pending)
    {
        if (_page.Fragments.Count == 0
            || !SectionPaginator.GetLayout(section).KeepWithNext
            || !pending.TryPeek(out var next)
            || !SectionPaginator.ShouldMoveWithNext(
                _document, section, next, _width, _pageHeight, _y, _measurer))
            return;
        StartNewPage();
    }

    bool LayoutUntilSectionCompletes(ref ISection section)
    {
        var continuation = false;
        while (true)
        {
            var remaining = _pageHeight - _y;
            var result = SectionPaginator.LayoutSection(
                _document, section, _width, remaining, _pageHeight, _measurer, continuation);
            if (TryApplyLayoutResult(result, ref section, ref continuation))
                return true;
        }
    }

    bool TryApplyLayoutResult(
        SectionLayoutResult result,
        ref ISection section,
        ref bool continuation)
    {
        switch (result)
        {
            case SectionLayoutResult.Fits fits:
                SectionPaginator.Place(_page, fits.Fragment, _y, _outline);
                _chapterTitle = _page.ChapterTitle ?? _chapterTitle;
                _y += fits.Fragment.HeightPt;
                _y += SectionPaginator.SpaceAfter(section);
                return true;

            case SectionLayoutResult.Split split:
                SectionPaginator.Place(_page, split.Head, _y, _outline);
                _chapterTitle = _page.ChapterTitle ?? _chapterTitle;
                _y += split.Head.HeightPt;
                StartNewPage();
                section = split.Tail;
                continuation = true;
                return false;

            case SectionLayoutResult.NeedsNewPage:
                return HandleNeedsNewPage(section, ref continuation);

            case SectionLayoutResult.Impossible impossible:
                _failures.Add(impossible.Failure);
                return true;

            default:
                return true;
        }
    }

    bool HandleNeedsNewPage(ISection section, ref bool continuation)
    {
        if (_page.Fragments.Count == 0 && _page.Blocks.Count == 0)
        {
            var remaining = _pageHeight - _y;
            _failures.Add(new LayoutFailure(
                LayoutFailureKind.UnsatisfiableKeepTogether,
                $"Section {section.GetType().Name} cannot fit on an empty page.",
                section.GetType(),
                _width,
                _pageHeight,
                origin: SectionPaginator.GetOrigin(section),
                pageBodyHeightPt: _pageHeight,
                remainingHeightPt: remaining));
            return true;
        }

        StartNewPage();
        continuation = false;
        return false;
    }

    void StartNewPage()
    {
        _page = SectionPaginator.CreatePage(_kind, _pages.Count + 1, _chapterTitle);
        _pages.Add(_page);
        _y = 0f;
    }
}