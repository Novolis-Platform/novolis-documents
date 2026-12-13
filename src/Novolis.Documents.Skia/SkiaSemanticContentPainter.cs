using Novolis.Documents;
using SkiaSharp;

namespace Novolis.Documents.Skia;

internal static class SkiaSemanticContentPainter
{
    internal static void Draw(
        SKCanvas canvas,
        Document document,
        IContent content,
        SKTypeface typeface,
        SKTypeface boldTypeface,
        SKTypeface monoTypeface,
        SkiaTextMeasurer measurer,
        float x,
        float y,
        float width)
    {
        switch (content)
        {
            case Text text:
                SkiaSemanticTextPainter.DrawText(canvas, document, text, typeface, boldTypeface, x, y, width);
                break;
            case Number number:
                SkiaSemanticTextPainter.DrawNumber(canvas, document, number, typeface, x, y, width);
                break;
            case Heading heading:
                SkiaSemanticTextPainter.DrawHeading(canvas, document, heading, boldTypeface, x, y, width);
                break;
            case Image image:
                SemanticDocumentPdfRenderer.DrawImage(canvas, image, x, y);
                break;
            case Rule rule:
                SkiaSemanticRulePainter.Draw(canvas, rule, x, y, width);
                break;
            case TableSection table:
                SkiaSemanticTablePainter.DrawSection(
                    canvas, document, table, typeface, boldTypeface, measurer, x, y, width);
                break;
            case Spacer:
                break;
            case KeyValue pair:
                SkiaSemanticKeyValuePainter.Draw(
                    canvas, document, pair, typeface, boldTypeface, monoTypeface, measurer, x, y, width);
                break;
            case Code code:
                SemanticDocumentPdfRenderer.DrawCode(canvas, document, code, typeface, monoTypeface, x, y, width);
                break;
            case ColumnsSection columns:
                SemanticDocumentPdfRenderer.DrawColumns(
                    canvas, document, columns, null, typeface, boldTypeface, monoTypeface, measurer, x, y, width);
                break;
            case IContainer container:
                SkiaSemanticContainerPainter.Draw(
                    canvas, document, container, typeface, boldTypeface, monoTypeface, measurer, x, y, width);
                break;
        }
    }
}

internal static class SkiaSemanticTextPainter
{
    internal static void DrawText(
        SKCanvas canvas, Document document, Text text, SKTypeface typeface, SKTypeface boldTypeface, float x, float y, float width) =>
        SemanticDocumentPdfRenderer.DrawWrappedText(
            canvas,
            text.Value,
            SemanticDocumentPdfRenderer.ResolveTypeface(typeface, boldTypeface, text.Style?.Bold ?? false),
            text.Style?.FontSizePt ?? document.Typography.BodyFontSizePt,
            text.Style?.LineHeight ?? document.Typography.LineHeight,
            x,
            y,
            width,
            text.Style?.Color ?? document.Theme.TextColor);

    internal static void DrawNumber(
        SKCanvas canvas, Document document, Number number, SKTypeface typeface, float x, float y, float width) =>
        SemanticDocumentPdfRenderer.DrawWrappedText(
            canvas,
            SemanticDocumentPdfRenderer.FormatNumber(number),
            typeface,
            document.Typography.BodyFontSizePt,
            document.Typography.LineHeight,
            x,
            y,
            width,
            document.Theme.TextColor);

    internal static void DrawHeading(
        SKCanvas canvas, Document document, Heading heading, SKTypeface boldTypeface, float x, float y, float width) =>
        SemanticDocumentPdfRenderer.DrawWrappedText(
            canvas,
            heading.Value,
            boldTypeface,
            SemanticDocumentPdfRenderer.HeadingSize(document, heading),
            document.Typography.LineHeight,
            x,
            y,
            width,
            heading.Style?.Color ?? document.Theme.TextColor);
}

internal static class SkiaSemanticRulePainter
{
    internal static void Draw(SKCanvas canvas, Rule rule, float x, float y, float width)
    {
        using var paint = new SKPaint
        {
            IsAntialias = true,
            Color = SemanticDocumentPdfRenderer.ToColor(rule.Color),
            StrokeWidth = rule.StrokeWidthPt,
        };
        canvas.DrawLine(x, y + 0.5f, x + width, y + 0.5f, paint);
    }
}

internal static class SkiaSemanticKeyValuePainter
{
    internal static void Draw(
        SKCanvas canvas,
        Document document,
        KeyValue pair,
        SKTypeface typeface,
        SKTypeface boldTypeface,
        SKTypeface monoTypeface,
        SkiaTextMeasurer measurer,
        float x,
        float y,
        float width)
    {
        SemanticDocumentPdfRenderer.DrawWrappedText(
            canvas,
            pair.Key,
            boldTypeface,
            document.Typography.BodyFontSizePt,
            document.Typography.LineHeight,
            x,
            y,
            width * 0.35f,
            document.Theme.TextColor);
        SkiaSemanticContentPainter.Draw(
            canvas,
            document,
            pair.Value,
            typeface,
            boldTypeface,
            monoTypeface,
            measurer,
            x + width * 0.35f,
            y,
            width * 0.65f);
    }
}

internal static class SkiaSemanticContainerPainter
{
    internal static void Draw(
        SKCanvas canvas,
        Document document,
        IContainer container,
        SKTypeface typeface,
        SKTypeface boldTypeface,
        SKTypeface monoTypeface,
        SkiaTextMeasurer measurer,
        float x,
        float y,
        float width)
    {
        var cy = y;
        foreach (var nested in container.Contents)
        {
            SkiaSemanticContentPainter.Draw(
                canvas, document, nested, typeface, boldTypeface, monoTypeface, measurer, x, cy, width);
            cy += SemanticDocumentPdfRenderer.MeasureContent(document, nested, width, measurer)
                + document.Typography.ParagraphSpacingPt;
        }
    }
}