using Novolis.Documents;
using SkiaSharp;

namespace Novolis.Documents.Skia;

internal sealed class SkiaFontBundle : IDisposable
{
    SkiaFontBundle(
        SKTypeface typeface,
        SKTypeface boldTypeface,
        SKTypeface monoTypeface,
        SkiaTextMeasurer measurer)
    {
        Typeface = typeface;
        BoldTypeface = boldTypeface;
        MonoTypeface = monoTypeface;
        Measurer = measurer;
    }

    public SKTypeface Typeface { get; }
    public SKTypeface BoldTypeface { get; }
    public SKTypeface MonoTypeface { get; }
    public SkiaTextMeasurer Measurer { get; }

    public static SkiaFontBundle LoadForTypography(Typography typography, DocumentPdfOptions options)
    {
        var typeface = SkiaFontLoader.LoadTypeface(options.BodyFontPath, bold: false, typography.BodyFontFamily);
        var boldTypeface = SkiaFontLoader.LoadTypeface(
            options.BoldFontPath ?? options.BodyFontPath,
            bold: true,
            typography.BodyFontFamily);
        var monoTypeface = SkiaFontLoader.LoadMonoTypeface(typography.CodeFontFamily);
        var measurer = new SkiaTextMeasurer(
            typeface,
            boldTypeface,
            monoTypeface,
            typography.CodeFontFamily);
        return new SkiaFontBundle(typeface, boldTypeface, monoTypeface, measurer);
    }

    public void Dispose()
    {
        Typeface.Dispose();
        BoldTypeface.Dispose();
        MonoTypeface.Dispose();
    }
}