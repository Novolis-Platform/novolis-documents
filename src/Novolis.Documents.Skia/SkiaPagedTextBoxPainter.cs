using Novolis.Documents.Layout;
using SkiaSharp;

namespace Novolis.Documents.Skia;

internal static class SkiaPagedTextBoxPainter
{
    internal static void Draw(
        SKCanvas canvas,
        TextBoxBlock box,
        SKTypeface typeface,
        float x,
        float y,
        float width)
    {
        var layout = SkiaPagedTextBoxLayout.Measure(box, typeface, width);
        SkiaPagedTextBoxChrome.Draw(canvas, box, x, y, width, layout.Height);
        SkiaPagedTextBoxText.Draw(canvas, box, typeface, x, y, layout);
    }
}

internal static class SkiaPagedTextBoxLayout
{
    internal readonly record struct Result(float Height, float Pad, float FontSize, float LineStep, float Gap, List<IReadOnlyList<string>> Wrapped);

    internal static Result Measure(TextBoxBlock box, SKTypeface typeface, float width)
    {
        var pad = System.Math.Max(0f, box.PaddingPt);
        var fontSize = System.Math.Max(6f, box.FontSizePt);
        var lineStep = fontSize * System.Math.Max(1f, box.LineHeight);
        var gap = System.Math.Max(0f, box.LineGapPt);
        var lines = box.Lines.Count == 0 ? (IReadOnlyList<string>)[string.Empty] : box.Lines;
        var textWidth = System.Math.Max(8f, width - pad * 2f);
        using var font = SkiaFontLoader.CreatePrintFont(typeface, fontSize);
        float contentH = 0f;
        var wrapped = new List<IReadOnlyList<string>>(lines.Count);
        foreach (var line in lines)
        {
            var parts = DocumentPdf.WrapLines(line, font, textWidth);
            wrapped.Add(parts);
            contentH += parts.Count * lineStep + gap;
        }

        return new Result(pad * 2f + contentH, pad, fontSize, lineStep, gap, wrapped);
    }
}

internal static class SkiaPagedTextBoxChrome
{
    internal static void Draw(SKCanvas canvas, TextBoxBlock box, float x, float y, float width, float height)
    {
        if (box.Background is { } bg)
        {
            using var fill = new SKPaint
            {
                IsAntialias = true,
                Color = new SKColor(bg.R, bg.G, bg.B),
                Style = SKPaintStyle.Fill,
            };
            canvas.DrawRect(x, y, width, height, fill);
        }

        if (box.BorderStrokePt > 0f)
        {
            var bc = box.BorderColor;
            using var border = new SKPaint
            {
                IsAntialias = true,
                Color = new SKColor(bc.R, bc.G, bc.B),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = box.BorderStrokePt,
            };
            canvas.DrawRect(x, y, width, height, border);
        }

        if (box.AccentBorderLeftPt > 0f)
        {
            var ac = box.AccentColor;
            using var accent = new SKPaint
            {
                IsAntialias = true,
                Color = new SKColor(ac.R, ac.G, ac.B),
                Style = SKPaintStyle.Fill,
            };
            canvas.DrawRect(x, y, box.AccentBorderLeftPt, height, accent);
        }
    }
}

internal static class SkiaPagedTextBoxText
{
    internal static void Draw(
        SKCanvas canvas,
        TextBoxBlock box,
        SKTypeface typeface,
        float x,
        float y,
        SkiaPagedTextBoxLayout.Result layout)
    {
        var ink = box.TextColor;
        using var paint = new SKPaint
        {
            IsAntialias = true,
            Color = new SKColor(ink.R, ink.G, ink.B),
        };
        using var font = SkiaFontLoader.CreatePrintFont(typeface, layout.FontSize);
        var ty = y + layout.Pad + layout.FontSize;
        foreach (var parts in layout.Wrapped)
        {
            foreach (var part in parts)
            {
                canvas.DrawText(part, x + layout.Pad, ty, SKTextAlign.Left, font, paint);
                ty += layout.LineStep;
            }

            ty += layout.Gap;
        }
    }
}