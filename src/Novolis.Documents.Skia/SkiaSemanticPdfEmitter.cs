using Novolis.Documents;
using Novolis.Documents.Layout;

namespace Novolis.Documents.Skia;

internal static class SkiaSemanticPdfEmitter
{
    internal static byte[] ToBytes(Document document, DocumentPdfOptions? options)
    {
        ArgumentNullException.ThrowIfNull(document);
        options ??= new DocumentPdfOptions();
        using var fonts = SkiaFontBundle.LoadForTypography(document.Typography, options);
        var plan = SectionPaginator.Paginate(document, fonts.Measurer);
        var pdfDocument = BuildPdfDocument(document.Meta, plan, options);
        var raw = SkiaPdfDocumentWriter.WritePages(
            document.Setup.Trim.Width.Points,
            document.Setup.Trim.Height.Points,
            plan.Pages,
            (canvas, page) => SemanticDocumentPdfRenderer.DrawPage(
                canvas,
                document,
                page,
                plan.Pages.Count,
                fonts.Typeface,
                fonts.BoldTypeface,
                fonts.MonoTypeface,
                fonts.Measurer));
        return PdfOutlineWriter.Append(raw, pdfDocument);
    }

    static PdfDocument BuildPdfDocument(
        DocumentMeta meta,
        PagePlan plan,
        DocumentPdfOptions options) =>
        options.Outlines is { Count: > 0 } custom
            ? PdfDocument.From(meta, plan, custom)
            : PdfDocument.From(meta, plan);
}