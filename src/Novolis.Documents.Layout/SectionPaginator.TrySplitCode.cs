using Novolis.Documents;
using Novolis.Math.Measure;

namespace Novolis.Documents.Layout;

internal static class SectionCodeSplit
{
    internal static bool TrySplitCode(
        Document document,
        Section section,
        Code code,
        List<IContent> head,
        float used,
        float separator,
        float after,
        float availableHeight,
        float pageHeight,
        float width,
        ITextMeasurer measurer,
        int contentIndex,
        out SectionLayoutResult result)
    {
        result = null!;
        var lines = WrapCodeLines(code, document, width, measurer);
        var lineHeight = CodeLineHeight(document, code);
        const float chrome = 12f;
        var lineCount = CountCodeLinesThatFit(lines, used, separator, after, availableHeight, chrome, lineHeight);
        if (lineCount <= 0)
            return TryFinishEmptyCodeSplit(
                head, section, code, chrome, lineHeight, width, pageHeight, availableHeight, out result);

        return TryFinishCodeSplit(
            section, code, head, lines, lineCount, used, separator, chrome, lineHeight, contentIndex, out result);
    }

    static IReadOnlyList<string> WrapCodeLines(Code code, Document document, float width, ITextMeasurer measurer)
    {
        var style = SectionPaginator.CodeTextStyle(document, code);
        var textWidth = System.Math.Max(8f, width - 12f);
        var lines = measurer.WrapLines(code.Source, textWidth, style);
        return lines.Count == 0 ? [string.Empty] : lines;
    }

    static float CodeLineHeight(Document document, Code code)
    {
        var style = SectionPaginator.CodeTextStyle(document, code);
        return System.Math.Max(style.FontSizePt, style.FontSizePt * style.LineHeight);
    }

    static int CountCodeLinesThatFit(
        IReadOnlyList<string> lines,
        float used,
        float separator,
        float after,
        float availableHeight,
        float chrome,
        float lineHeight)
    {
        var room = System.Math.Max(0f, availableHeight - used - separator - after - chrome);
        return System.Math.Min(lines.Count, System.Math.Max(0, (int)System.Math.Floor(room / lineHeight)));
    }

    static bool TryFinishEmptyCodeSplit(
        List<IContent> head,
        Section section,
        Code code,
        float chrome,
        float lineHeight,
        float width,
        float pageHeight,
        float availableHeight,
        out SectionLayoutResult result)
    {
        if (head.Count > 0)
        {
            result = null!;
            return false;
        }

        if (chrome + lineHeight > pageHeight)
        {
            result = new SectionLayoutResult.Impossible(new LayoutFailure(
                LayoutFailureKind.SectionTooLarge,
                $"Code line measures {chrome + lineHeight:0.##} points, larger than the page body.",
                section.GetType(),
                width,
                pageHeight,
                chrome + lineHeight,
                origin: code.Origin ?? section.Origin,
                pageBodyHeightPt: pageHeight,
                remainingHeightPt: availableHeight));
            return true;
        }

        result = new SectionLayoutResult.NeedsNewPage();
        return true;
    }

    static bool TryFinishCodeSplit(
        Section section,
        Code code,
        List<IContent> head,
        IReadOnlyList<string> lines,
        int lineCount,
        float used,
        float separator,
        float chrome,
        float lineHeight,
        int contentIndex,
        out SectionLayoutResult result)
    {
        head.Add(new Code(string.Join("\n", lines.Take(lineCount)), code.Language)
        {
            Origin = code.Origin,
        });
        var tailContents = BuildCodeTailContents(section, code, lines, lineCount, contentIndex);
        var height = used + separator + chrome + lineCount * lineHeight;
        result = new SectionLayoutResult.Split(
            new FlowFragment(section, head, height),
            new Section(tailContents, section.Layout with { SpaceBefore = 0f })
            {
                Origin = section.Origin,
            });
        return true;
    }

    static List<IContent> BuildCodeTailContents(
        Section section,
        Code code,
        IReadOnlyList<string> lines,
        int lineCount,
        int contentIndex)
    {
        var tailContents = new List<IContent>();
        if (lineCount < lines.Count)
        {
            tailContents.Add(new Code(string.Join("\n", lines.Skip(lineCount)), code.Language)
            {
                Origin = code.Origin,
            });
        }

        tailContents.AddRange(section.Contents.Skip(contentIndex + 1));
        return tailContents;
    }
}