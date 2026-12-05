using Novolis.Documents;
using Novolis.Math.Measure;

namespace Novolis.Documents.Layout;

internal static class DocumentBlockPlacement
{
    internal static void PlaceParagraph(
        ParagraphBlock paragraph,
        PagedDocument document,
        ITextMeasurer measurer,
        float width,
        float contentHeight,
        ref float y,
        List<PlacedBlock> blocks,
        Action flush)
    {
        var style = DocumentPaginator.BodyStyle(document.Typography);
        var lines = measurer.WrapLines(paragraph.Text, width, style);
        var lineStep = System.Math.Max(1f, style.FontSizePt * style.LineHeight);
        PlaceParagraphSlices(
            lines, style, lineStep, document.Typography.ParagraphSpacingPt,
            contentHeight, ref y, blocks, flush);
    }

    static void PlaceParagraphSlices(
        IReadOnlyList<string> lines,
        TextStyle style,
        float lineStep,
        float spacing,
        float contentHeight,
        ref float y,
        List<PlacedBlock> blocks,
        Action flush)
    {
        if (lines.Count == 0)
            lines = [string.Empty];

        var index = 0;
        while (index < lines.Count)
        {
            var take = TakeLineChunk(lines.Count, index, lineStep, contentHeight, ref y, blocks, flush);
            var slice = lines.Skip(index).Take(take).ToArray();
            var chunk = slice.Length == 1
                ? slice[0]
                : string.Join(' ', slice.Where(static l => l.Length > 0));
            var height = System.Math.Max(style.FontSizePt, take * lineStep);
            blocks.Add(new PlacedBlock(new ParagraphBlock { Text = chunk }, y, height));
            y += height + spacing;
            index += take;
            if (index < lines.Count)
                flush();
        }
    }

    internal static void PlaceCode(
        CodeBlock code,
        PagedDocument document,
        ITextMeasurer measurer,
        float width,
        float contentHeight,
        ref float y,
        List<PlacedBlock> blocks,
        Action flush)
    {
        _ = measurer;
        _ = width;
        var lines = code.ResolveLines();
        var lineStep = System.Math.Max(1f, code.FontSizePt * code.LineHeight);
        var chrome = code.PaddingPt * 2f;
        var index = 0;
        var lineNumber = code.FirstLineNumber;
        while (index < lines.Count)
        {
            var take = TakeLineChunk(lines.Count, index, lineStep, contentHeight, ref y, blocks, flush, chrome);
            var sliceLines = lines.Skip(index).Take(take).ToArray();
            var height = chrome + take * lineStep;
            blocks.Add(new PlacedBlock(BuildCodeSlice(code, sliceLines, lineNumber), y, height));
            y += height + document.Typography.ParagraphSpacingPt;
            index += take;
            lineNumber += take;
            if (index < lines.Count)
                flush();
        }
    }

    static CodeBlock BuildCodeSlice(CodeBlock code, CodeLine[] sliceLines, int lineNumber) => new()
    {
        Lines = [],
        StyledLines = sliceLines,
        Language = code.Language,
        ShowLineNumbers = code.ShowLineNumbers,
        FirstLineNumber = lineNumber,
        LineNumberColor = code.LineNumberColor,
        PaddingPt = code.PaddingPt,
        FontSizePt = code.FontSizePt,
        LineHeight = code.LineHeight,
        Background = code.Background,
        BorderStrokePt = code.BorderStrokePt,
        BorderColor = code.BorderColor,
        AccentBorderLeftPt = code.AccentBorderLeftPt,
        AccentColor = code.AccentColor,
        TextColor = code.TextColor,
    };

    internal static void PlaceTextBox(
        TextBoxBlock box,
        PagedDocument document,
        ITextMeasurer measurer,
        float width,
        float contentHeight,
        ref float y,
        List<PlacedBlock> blocks,
        Action flush)
    {
        var lines = box.Lines.Count == 0 ? (IReadOnlyList<string>)[string.Empty] : box.Lines;
        var style = box.UseMonospaceFont
            ? new TextStyle(document.Typography.CodeFontFamily, box.FontSizePt, box.LineHeight)
            : new TextStyle(document.Typography.BodyFontFamily, box.FontSizePt, box.LineHeight);
        var textWidth = System.Math.Max(8f, width - box.PaddingPt * 2f);
        var lineStep = System.Math.Max(1f, box.FontSizePt * box.LineHeight) + box.LineGapPt;
        var chrome = box.PaddingPt * 2f;
        var index = 0;
        while (index < lines.Count)
        {
            var take = TakeLineChunk(lines.Count, index, lineStep, contentHeight, ref y, blocks, flush, chrome);
            var sliceLines = lines.Skip(index).Take(take).ToArray();
            var height = MeasureTextBoxSliceHeight(sliceLines, take, chrome, lineStep, textWidth, style, box.LineGapPt, measurer);
            blocks.Add(new PlacedBlock(BuildTextBoxSlice(box, sliceLines), y, height));
            y += height + document.Typography.ParagraphSpacingPt;
            index += take;
            if (index < lines.Count)
                flush();
        }
    }

    static float MeasureTextBoxSliceHeight(
        string[] sliceLines,
        int take,
        float chrome,
        float lineStep,
        float textWidth,
        TextStyle style,
        float lineGapPt,
        ITextMeasurer measurer)
    {
        var height = chrome + take * lineStep;
        float measured = chrome;
        foreach (var line in sliceLines)
            measured += System.Math.Max(lineStep, measurer.MeasureHeight(line, textWidth, style) + lineGapPt);
        return System.Math.Max(height, measured);
    }

    static TextBoxBlock BuildTextBoxSlice(TextBoxBlock box, string[] sliceLines) => new()
    {
        Lines = sliceLines,
        PaddingPt = box.PaddingPt,
        BorderStrokePt = box.BorderStrokePt,
        BorderColor = box.BorderColor,
        Background = box.Background,
        AccentBorderLeftPt = box.AccentBorderLeftPt,
        AccentColor = box.AccentColor,
        FontSizePt = box.FontSizePt,
        LineHeight = box.LineHeight,
        LineGapPt = box.LineGapPt,
        TextColor = box.TextColor,
        UseMonospaceFont = box.UseMonospaceFont,
    };

    static int TakeLineChunk(
        int lineCount,
        int index,
        float lineStep,
        float contentHeight,
        ref float y,
        List<PlacedBlock> blocks,
        Action flush,
        float chrome = 0f)
    {
        if (y + chrome + lineStep > contentHeight && blocks.Count > 0)
            flush();
        var remaining = System.Math.Max(lineStep, contentHeight - y - chrome);
        var maxLines = System.Math.Max(1, (int)(remaining / lineStep));
        var take = System.Math.Min(maxLines, lineCount - index);
        return take <= 0 ? 1 : take;
    }
}