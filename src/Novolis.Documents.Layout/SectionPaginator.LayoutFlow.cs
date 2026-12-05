using Novolis.Documents;
using Novolis.Math.Measure;

namespace Novolis.Documents.Layout;

internal static class SectionFlowLayout
{
    internal static SectionLayoutResult LayoutFlow(
        Document document,
        Section section,
        float width,
        float availableHeight,
        float pageHeight,
        ITextMeasurer measurer,
        float before,
        float after)
    {
        var fullHeight = SectionPaginator.MeasureContents(document, section.Contents, width, measurer) + before + after;
        if (fullHeight <= availableHeight)
            return new SectionLayoutResult.Fits(new FlowFragment(section, section.Contents, fullHeight - after));

        if (section.Layout.KeepTogether && fullHeight <= pageHeight)
            return new SectionLayoutResult.NeedsNewPage();

        return SplitFlowSection(
            document, section, width, availableHeight, pageHeight, measurer, before, after);
    }

    static SectionLayoutResult SplitFlowSection(
        Document document,
        Section section,
        float width,
        float availableHeight,
        float pageHeight,
        ITextMeasurer measurer,
        float before,
        float after)
    {
        var head = new List<IContent>();
        var used = before;
        for (var index = 0; index < section.Contents.Count; index++)
        {
            var content = section.Contents[index];
            var itemHeight = SectionPaginator.MeasureContent(document, content, width, measurer);
            var separator = head.Count == 0 ? 0f : SectionPaginator.ParagraphSpacing(document);
            if (used + separator + itemHeight + after <= availableHeight)
            {
                head.Add(content);
                used += separator + itemHeight;
                continue;
            }

            if (TrySplitFlowText(
                    document, section, content, head, used, separator, after,
                    availableHeight, width, measurer, index,
                    out var textSplit))
                return textSplit;

            if (content is Code codeContent
                && SectionCodeSplit.TrySplitCode(
                    document, section, codeContent, head, used, separator, after,
                    availableHeight, pageHeight, width, measurer, index,
                    out var codeSplit))
                return codeSplit;

            if (head.Count == 0)
                return HandleOversizedFlowItem(
                    section, content, itemHeight, width, pageHeight, availableHeight);

            return BuildFlowTailSplit(section, head, used, index);
        }

        return new SectionLayoutResult.Split(
            new FlowFragment(section, head, used),
            new Section([], section.Layout with { SpaceBefore = 0f }) { Origin = section.Origin });
    }

    static bool TrySplitFlowText(
        Document document,
        Section section,
        IContent content,
        List<IContent> head,
        float used,
        float separator,
        float after,
        float availableHeight,
        float width,
        ITextMeasurer measurer,
        int index,
        out SectionLayoutResult result)
    {
        result = null!;
        if (content is not Text text)
            return false;

        var style = SectionPaginator.TextStyleFor(document, text.Style);
        var lines = measurer.WrapLines(text.Value, System.Math.Max(8f, width), style);
        var lineHeight = System.Math.Max(style.FontSizePt, style.FontSizePt * document.Typography.LineHeight);
        var room = System.Math.Max(0f, availableHeight - used - separator - after);
        var lineCount = System.Math.Min(lines.Count, System.Math.Max(0, (int)System.Math.Floor(room / lineHeight)));
        if (lineCount <= 0)
            return false;

        head.Add(new Text(string.Join("\n", lines.Take(lineCount)), text.Style));
        var tailContents = new List<IContent> { new Text(string.Join("\n", lines.Skip(lineCount)), text.Style) };
        tailContents.AddRange(section.Contents.Skip(index + 1));
        var height = used + separator + lineCount * lineHeight;
        result = new SectionLayoutResult.Split(
            new FlowFragment(section, head, height),
            new Section(tailContents, section.Layout with { SpaceBefore = 0f }) { Origin = section.Origin });
        return true;
    }

    static SectionLayoutResult HandleOversizedFlowItem(
        Section section,
        IContent content,
        float itemHeight,
        float width,
        float pageHeight,
        float availableHeight)
    {
        if (itemHeight > pageHeight)
        {
            var contentOrigin = content is Code code ? code.Origin : section.Origin;
            return new SectionLayoutResult.Impossible(new LayoutFailure(
                LayoutFailureKind.SectionTooLarge,
                $"Content in {section.GetType().Name} measures {itemHeight:0.##} points, larger than the page body.",
                section.GetType(),
                width,
                pageHeight,
                itemHeight,
                origin: contentOrigin,
                pageBodyHeightPt: pageHeight,
                remainingHeightPt: availableHeight));
        }

        return new SectionLayoutResult.NeedsNewPage();
    }

    static SectionLayoutResult BuildFlowTailSplit(
        Section section,
        List<IContent> head,
        float used,
        int index)
    {
        var remainingSection = new Section(
            section.Contents.Skip(index).ToArray(),
            section.Layout with { SpaceBefore = 0f })
        {
            Origin = section.Origin,
        };
        return new SectionLayoutResult.Split(new FlowFragment(section, head, used), remainingSection);
    }
}