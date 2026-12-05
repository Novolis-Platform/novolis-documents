using System.Globalization;
using System.Text;

namespace Novolis.Documents.Skia;

internal static class PdfOutlineUpdateWriter
{
    internal static byte[] Write(byte[] pdf, PdfStructure structure, List<OutlineNode> nodes)
    {
        var ids = AllocateObjectIds(structure.Size, nodes.Count);
        var builder = new PdfOutlineObjectAppender(pdf);
        AppendOutlineItems(builder, structure, nodes, ids);
        AppendRoots(builder, nodes, ids);
        return builder.Complete(pdf, structure, ids);
    }

    static PdfOutlineObjectIds AllocateObjectIds(int structureSize, int nodeCount)
    {
        var next = structureSize;
        var itemIds = new int[nodeCount];
        for (var i = 0; i < nodeCount; i++)
            itemIds[i] = next++;
        return new PdfOutlineObjectIds(itemIds, next++, next++);
    }

    static void AppendOutlineItems(
        PdfOutlineObjectAppender builder,
        PdfStructure structure,
        List<OutlineNode> nodes,
        PdfOutlineObjectIds ids)
    {
        for (var i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            var page = structure.Pages[node.PageIndex];
            var body = BuildOutlineItemBody(node, page, ids);
            builder.AddObject(ids.ItemIds[i], body);
        }
    }

    static string BuildOutlineItemBody(OutlineNode node, PdfPageRef page, PdfOutlineObjectIds ids)
    {
        var height = page.Height.ToString("0.###", CultureInfo.InvariantCulture);
        var body = new StringBuilder();
        body.Append("<< /Title ").Append(PdfOutlineUtf16Hex.Encode(node.Title)).Append('\n');
        body.Append("/Parent ").Append(ids.ObjectId(node.ParentIndex)).Append(" 0 R\n");
        if (node.PrevIndex >= 0)
            body.Append("/Prev ").Append(ids.ItemIds[node.PrevIndex]).Append(" 0 R\n");
        if (node.NextIndex >= 0)
            body.Append("/Next ").Append(ids.ItemIds[node.NextIndex]).Append(" 0 R\n");
        if (node.FirstChildIndex >= 0)
            body.Append("/First ").Append(ids.ItemIds[node.FirstChildIndex]).Append(" 0 R\n");
        if (node.LastChildIndex >= 0)
            body.Append("/Last ").Append(ids.ItemIds[node.LastChildIndex]).Append(" 0 R\n");
        if (node.ChildCount > 0)
            body.Append("/Count ").Append(node.ChildCount.ToString(CultureInfo.InvariantCulture)).Append('\n');
        body.Append("/Dest [").Append(page.ObjectNumber).Append(" 0 R /XYZ 0 ").Append(height).Append(" null]\n>>");
        return body.ToString();
    }

    static void AppendRoots(PdfOutlineObjectAppender builder, List<OutlineNode> nodes, PdfOutlineObjectIds ids)
    {
        var roots = new List<int>();
        for (var i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].ParentIndex < 0)
                roots.Add(i);
        }

        builder.AddObject(
            ids.OutlineId,
            "<< /Type /Outlines\n/First "
            + ids.ItemIds[roots[0]].ToString(CultureInfo.InvariantCulture)
            + " 0 R\n/Last "
            + ids.ItemIds[roots[^1]].ToString(CultureInfo.InvariantCulture)
            + " 0 R\n/Count "
            + roots.Count.ToString(CultureInfo.InvariantCulture)
            + " >>");
    }

}

internal readonly record struct PdfOutlineObjectIds(int[] ItemIds, int OutlineId, int CatalogId)
{
    internal int ObjectId(int index) => index < 0 ? OutlineId : ItemIds[index];
}

internal static class PdfOutlineUtf16Hex
{
    internal static string Encode(string text)
    {
        var bytes = Encoding.BigEndianUnicode.GetBytes(text);
        var hex = new StringBuilder(bytes.Length * 2 + 6);
        hex.Append("<FEFF");
        foreach (var b in bytes)
            hex.Append(b.ToString("X2", CultureInfo.InvariantCulture));
        hex.Append('>');
        return hex.ToString();
    }
}

internal sealed class PdfOutlineObjectAppender
{
    readonly StringBuilder _appended = new();
    readonly int _baseLength;
    readonly List<(int Id, int Offset)> _offsets = [];

    internal PdfOutlineObjectAppender(byte[] pdf)
    {
        if (pdf.Length == 0 || pdf[^1] != (byte)'\n')
            _appended.Append('\n');
        _baseLength = pdf.Length + (pdf.Length == 0 || pdf[^1] == (byte)'\n' ? 0 : 1);
    }

    internal void AddObject(int id, string body)
    {
        var offset = _baseLength + Encoding.ASCII.GetByteCount(_appended.ToString());
        _offsets.Add((id, offset));
        _appended.Append(id.ToString(CultureInfo.InvariantCulture));
        _appended.Append(" 0 obj\n");
        _appended.Append(body);
        if (!body.EndsWith('\n'))
            _appended.Append('\n');
        _appended.Append("endobj\n");
    }

    internal byte[] Complete(byte[] pdf, PdfStructure structure, PdfOutlineObjectIds ids)
    {
        var catalog = structure.CatalogDictionary.TrimEnd();
        if (!catalog.EndsWith(">>", StringComparison.Ordinal))
            throw new InvalidOperationException("PDF outline bookmarks could not be written.");
        var updatedCatalog = catalog[..^2]
            + "/Outlines "
            + ids.OutlineId.ToString(CultureInfo.InvariantCulture)
            + " 0 R >>";
        AddObject(ids.CatalogId, updatedCatalog);
        AppendXrefAndTrailer(structure, ids);
        var tail = Encoding.ASCII.GetBytes(_appended.ToString());
        var result = new byte[pdf.Length + tail.Length];
        Buffer.BlockCopy(pdf, 0, result, 0, pdf.Length);
        Buffer.BlockCopy(tail, 0, result, pdf.Length, tail.Length);
        return result;
    }

    void AppendXrefAndTrailer(PdfStructure structure, PdfOutlineObjectIds ids)
    {
        var xrefAt = _baseLength + Encoding.ASCII.GetByteCount(_appended.ToString());
        _appended.Append("xref\n");
        _appended.Append(ids.ItemIds[0].ToString(CultureInfo.InvariantCulture));
        _appended.Append(' ');
        _appended.Append((ids.CatalogId - ids.ItemIds[0] + 1).ToString(CultureInfo.InvariantCulture));
        _appended.Append('\n');
        foreach (var (_, offset) in _offsets)
        {
            _appended.Append(offset.ToString("D10", CultureInfo.InvariantCulture));
            _appended.Append(" 00000 n \n");
        }

        var next = ids.CatalogId + 1;
        _appended.Append("trailer\n<< /Size ");
        _appended.Append(next.ToString(CultureInfo.InvariantCulture));
        _appended.Append("\n/Root ");
        _appended.Append(ids.CatalogId.ToString(CultureInfo.InvariantCulture));
        _appended.Append(" 0 R\n");
        if (structure.Info > 0)
        {
            _appended.Append("/Info ");
            _appended.Append(structure.Info.ToString(CultureInfo.InvariantCulture));
            _appended.Append(" 0 R\n");
        }

        _appended.Append("/Prev ");
        _appended.Append(structure.StartXref.ToString(CultureInfo.InvariantCulture));
        _appended.Append(" >>\nstartxref\n");
        _appended.Append(xrefAt.ToString(CultureInfo.InvariantCulture));
        _appended.Append("\n%%EOF\n");
    }
}