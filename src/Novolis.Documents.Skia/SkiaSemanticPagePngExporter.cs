using Novolis.Documents;
using Novolis.Documents.Layout;
using SkiaSharp;

namespace Novolis.Documents.Skia;

internal static class SkiaSemanticPagePngExporter
{
    internal static IReadOnlyList<byte[]> Export(Document document, DocumentPdfOptions? options)
    {
        ArgumentNullException.ThrowIfNull(document);
        options ??= new DocumentPdfOptions();
        using var fonts = SkiaFontBundle.LoadForTypography(document.Typography, options);
        var plan = SectionPaginator.Paginate(document, fonts.Measurer);
        return EncodePages(document, plan, fonts, fonts.Measurer);
    }

    static List<byte[]> EncodePages(
        Document document,
        PagePlan plan,
        SkiaFontBundle fonts,
        SkiaTextMeasurer measurer)
    {
        var width = document.Setup.Trim.Width.Points;
        var height = document.Setup.Trim.Height.Points;
        const float scale = 2f;
        var pages = new List<byte[]>(plan.Pages.Count);
        foreach (var page in plan.Pages)
            pages.Add(EncodeOnePage(document, page, plan.Pages.Count, width, height, scale, fonts, measurer));
        return pages;
    }

    static byte[] EncodeOnePage(
        Document document,
        PageSlice page,
        int pageCount,
        float width,
        float height,
        float scale,
        SkiaFontBundle fonts,
        SkiaTextMeasurer measurer)
    {
        var pxW = System.Math.Max(1, (int)System.Math.Ceiling(width * scale));
        var pxH = System.Math.Max(1, (int)System.Math.Ceiling(height * scale));
        using var bitmap = new SKBitmap(pxW, pxH, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        canvas.Scale(scale);
        SemanticDocumentPdfRenderer.DrawPage(
            canvas,
            document,
            page,
            pageCount,
            fonts.Typeface,
            fonts.BoldTypeface,
            fonts.MonoTypeface,
            measurer);
        canvas.Flush();
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100)
            ?? throw new InvalidOperationException("Page PNG encode failed.");
        return data.ToArray();
    }
}