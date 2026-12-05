using Novolis.Documents.Layout;
using SkiaSharp;

namespace Novolis.Documents.Skia;

internal static class SkiaPdfDocumentWriter
{
    internal static byte[] WritePages(
        float pageWidth,
        float pageHeight,
        IReadOnlyList<PageSlice> pages,
        Action<SKCanvas, PageSlice> drawPage)
    {
        using var stream = new MemoryStream();
        using (var pdf = SKDocument.CreatePdf(stream))
        {
            ArgumentNullException.ThrowIfNull(pdf);
            foreach (var page in pages)
            {
                using var canvas = pdf.BeginPage(pageWidth, pageHeight);
                drawPage(canvas, page);
                pdf.EndPage();
            }

            pdf.Close();
        }

        return stream.ToArray();
    }
}