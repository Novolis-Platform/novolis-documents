using Novolis.Documents.Layout;

namespace Novolis.Documents.Skia;

/// <summary>
/// Appends a PDF outline tree for document headings.
/// SkiaSharp does not write <c>/Outlines</c>, so this is an incremental update the Novolis PDF parser follows via <c>/Prev</c>.
/// </summary>
static class PdfOutlineWriter
{
    public static byte[] Append(byte[] pdf, PdfDocument document)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(document);

        var nodes = Flatten(document.Outlines);
        if (nodes.Count == 0)
            return pdf;

        if (!PdfStructureReader.TryRead(pdf, out var structure))
            throw new InvalidOperationException("PDF outline bookmarks could not be written.");

        foreach (var node in nodes)
        {
            if (node.PageIndex < 0 || node.PageIndex >= structure.Pages.Count)
                throw new InvalidOperationException("PDF outline bookmarks could not be written.");
        }

        return PdfOutlineUpdateWriter.Write(pdf, structure, nodes);
    }

    static List<OutlineNode> Flatten(IReadOnlyList<PdfOutlineEntry> entries)
    {
        var nodes = new List<OutlineNode>();
        PdfOutlineNodeCollector.Collect(entries, parentIndex: -1, nodes);
        return nodes;
    }
}