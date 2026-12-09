using Novolis.Documents;
using Novolis.Documents.Layout;
using SkiaSharp;

namespace Novolis.Documents.Skia;

internal static class SkiaPagedCodePainter
{
    internal static void Draw(
        SKCanvas canvas,
        CodeBlock code,
        SKTypeface monoTypeface,
        float x,
        float y,
        float width)
    {
        var layout = SkiaPagedCodeLayout.Compute(code, width);
        SkiaPagedCodeChrome.DrawBackground(canvas, code, x, y, width, layout.Height);
        SkiaPagedCodeChrome.DrawBorders(canvas, code, x, y, width, layout.Height);
        SkiaPagedCodeLines.Draw(canvas, code, monoTypeface, x, y, width, layout);
    }
}

internal static class SkiaPagedCodeLayout
{
    internal readonly record struct Result(float Height, float Pad, float FontSize, float LineStep, float Gutter, float TextLeft);

    internal static Result Compute(CodeBlock code, float width)
    {
        var pad = System.Math.Max(0f, code.PaddingPt);
        var fontSize = System.Math.Max(6f, code.FontSizePt);
        var lineStep = fontSize * System.Math.Max(1f, code.LineHeight);
        var lines = code.ResolveLines();
        var height = pad * 2f + System.Math.Max(1, lines.Count) * lineStep;
        _ = width;
        return new Result(height, pad, fontSize, lineStep, 0f, 0f);
    }

    internal static Result WithGutter(Result layout, CodeBlock code, SKFont font)
    {
        var gutter = 0f;
        if (code.ShowLineNumbers)
        {
            var lines = code.ResolveLines();
            var lastNum = code.FirstLineNumber + System.Math.Max(0, lines.Count - 1);
            var digits = System.Math.Max(2, lastNum.ToString().Length);
            gutter = font.MeasureText(new string('0', digits)) + 8f;
        }

        return layout with { Gutter = gutter, TextLeft = layout.Pad + gutter };
    }
}

internal static class SkiaPagedCodeChrome
{
    internal static void DrawBackground(SKCanvas canvas, CodeBlock code, float x, float y, float width, float height)
    {
        if (code.Background is not { } bg)
            return;
        using var fill = new SKPaint
        {
            IsAntialias = true,
            Color = new SKColor(bg.R, bg.G, bg.B),
            Style = SKPaintStyle.Fill,
        };
        canvas.DrawRect(x, y, width, height, fill);
    }

    internal static void DrawBorders(SKCanvas canvas, CodeBlock code, float x, float y, float width, float height)
    {
        if (code.BorderStrokePt > 0f)
        {
            var bc = code.BorderColor;
            using var border = new SKPaint
            {
                IsAntialias = true,
                Color = new SKColor(bc.R, bc.G, bc.B),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = code.BorderStrokePt,
            };
            canvas.DrawRect(x, y, width, height, border);
        }

        if (code.AccentBorderLeftPt > 0f)
        {
            var ac = code.AccentColor;
            using var accent = new SKPaint
            {
                IsAntialias = true,
                Color = new SKColor(ac.R, ac.G, ac.B),
                Style = SKPaintStyle.Fill,
            };
            canvas.DrawRect(x, y, code.AccentBorderLeftPt, height, accent);
        }
    }
}

internal static class SkiaPagedCodeLines
{
    internal static void Draw(
        SKCanvas canvas,
        CodeBlock code,
        SKTypeface monoTypeface,
        float x,
        float y,
        float width,
        SkiaPagedCodeLayout.Result layout)
    {
        using var font = SkiaFontLoader.CreatePrintFont(monoTypeface, layout.FontSize);
        layout = SkiaPagedCodeLayout.WithGutter(layout, code, font);
        var textLeft = x + layout.Pad + layout.Gutter;
        canvas.Save();
        canvas.ClipRect(new SKRect(x, y, x + width, y + layout.Height));
        var ty = y + layout.Pad + layout.FontSize;
        var lineNo = code.FirstLineNumber;
        foreach (var line in code.ResolveLines())
        {
            if (code.ShowLineNumbers)
                DrawLineNumber(canvas, code, font, textLeft, ty, lineNo);
            DrawLineSpans(canvas, code, font, textLeft, ty, line);
            ty += layout.LineStep;
            lineNo++;
        }

        canvas.Restore();
    }

    static void DrawLineNumber(SKCanvas canvas, CodeBlock code, SKFont font, float textLeft, float ty, int lineNo)
    {
        var ln = code.LineNumberColor;
        using var lnPaint = new SKPaint
        {
            IsAntialias = true,
            Color = new SKColor(ln.R, ln.G, ln.B),
        };
        var label = lineNo.ToString();
        var labelW = font.MeasureText(label);
        canvas.DrawText(label, textLeft - 6f - labelW, ty, SKTextAlign.Left, font, lnPaint);
    }

    static void DrawLineSpans(
        SKCanvas canvas,
        CodeBlock code,
        SKFont font,
        float textLeft,
        float ty,
        CodeLine line)
    {
        var tx = textLeft;
        foreach (var span in line.Spans)
        {
            if (string.IsNullOrEmpty(span.Text))
                continue;
            var ink = span.Color ?? code.TextColor;
            using var paint = new SKPaint
            {
                IsAntialias = true,
                Color = new SKColor(ink.R, ink.G, ink.B),
            };
            canvas.DrawText(span.Text, tx, ty, SKTextAlign.Left, font, paint);
            tx += font.MeasureText(span.Text);
        }
    }
}