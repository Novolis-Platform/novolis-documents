using System.Globalization;
using System.Text.RegularExpressions;

namespace Novolis.Documents.Skia;

internal static class PdfStructureReader
{
    static readonly Regex PagesRef = new(@"/Pages\s+(\d+)\s+\d+\s+R", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    internal static bool TryRead(byte[] pdf, out PdfStructure structure)
    {
        structure = default;
        if (!TryReadStartXref(pdf, out var startXref))
            return false;
        if (!TryReadXrefOffsets(pdf, startXref, out var offsets, out var trailerPosition))
            return false;
        if (!TryReadTrailer(pdf, trailerPosition, offsets, out var size, out var root, out var info))
            return false;
        if (!TryReadCatalog(pdf, offsets, root, out var catalogDict))
            return false;
        var pages = new List<PdfPageRef>();
        if (!PdfPageTreeCollector.Collect(pdf, offsets, catalogDict, pages))
            return false;
        if (pages.Count == 0)
            return false;

        structure = new PdfStructure(size, root, info, startXref, catalogDict, pages);
        return true;
    }

    static bool TryReadStartXref(byte[] pdf, out int startXref)
    {
        startXref = 0;
        var startToken = PdfBinaryParsing.LastIndexOf(pdf, "startxref"u8);
        if (startToken < 0
            || !PdfBinaryParsing.TryReadInt(pdf, startToken + "startxref".Length, out startXref, out _))
            return false;
        return startXref >= 0 && startXref < pdf.Length && PdfBinaryParsing.StartsWith(pdf, startXref, "xref"u8);
    }

    static bool TryReadXrefOffsets(
        byte[] pdf,
        int startXref,
        out Dictionary<int, int> offsets,
        out int trailerPosition)
    {
        offsets = new Dictionary<int, int>();
        var position = startXref + "xref".Length;
        while (position < pdf.Length)
        {
            position = PdfBinaryParsing.SkipWhitespace(pdf, position);
            if (PdfBinaryParsing.StartsWith(pdf, position, "trailer"u8))
                break;
            if (!PdfBinaryParsing.TryReadInt(pdf, position, out var startId, out position))
                return Fail(out trailerPosition);
            if (!PdfBinaryParsing.TryReadInt(pdf, position, out var count, out position))
                return Fail(out trailerPosition);
            if (!PdfXrefTableReader.ReadEntries(pdf, ref position, startId, count, offsets))
                return Fail(out trailerPosition);
        }

        trailerPosition = PdfBinaryParsing.SkipWhitespace(pdf, position);
        if (!PdfBinaryParsing.StartsWith(pdf, trailerPosition, "trailer"u8))
            return Fail(out trailerPosition);
        return true;
    }

    static bool Fail(out int trailerPosition)
    {
        trailerPosition = 0;
        return false;
    }

    static bool TryReadTrailer(
        byte[] pdf,
        int position,
        Dictionary<int, int> offsets,
        out int size,
        out int root,
        out int info)
    {
        size = 0;
        root = 0;
        info = 0;
        var trailer = PdfBinaryParsing.ReadDictionary(pdf, position);
        if (trailer is null)
            return false;
        if (!PdfBinaryParsing.TryMatch(trailer, @"/Size\s+(\d+)", out var sizeText) || !int.TryParse(sizeText, out size))
            return false;
        if (!PdfBinaryParsing.TryMatch(trailer, @"/Root\s+(\d+)\s+\d+\s+R", out var rootText) || !int.TryParse(rootText, out root))
            return false;
        if (PdfBinaryParsing.TryMatch(trailer, @"/Info\s+(\d+)\s+\d+\s+R", out var infoText))
            int.TryParse(infoText, out info);
        return offsets.ContainsKey(root);
    }

    static bool TryReadCatalog(byte[] pdf, Dictionary<int, int> offsets, int root, out string catalogDict)
    {
        catalogDict = string.Empty;
        if (!offsets.TryGetValue(root, out var catalogOffset))
            return false;
        var catalogObject = PdfBinaryParsing.ReadObject(pdf, catalogOffset);
        var dict = PdfBinaryParsing.ExtractDictionary(catalogObject);
        if (dict is null || !PagesRef.IsMatch(dict))
            return false;
        catalogDict = dict;
        return true;
    }
}

internal static class PdfPageTreeCollector
{
    static readonly Regex KidsRefs = new(@"(\d+)\s+\d+\s+R", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    static readonly Regex MediaBox = new(
        @"/MediaBox\s*\[\s*([0-9.+-]+)\s+([0-9.+-]+)\s+([0-9.+-]+)\s+([0-9.+-]+)\s*\]",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);
    static readonly Regex TypePage = new(@"/Type\s*/Page\b", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    static readonly Regex TypePages = new(@"/Type\s*/Pages\b", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    static readonly Regex PagesRef = new(@"/Pages\s+(\d+)\s+\d+\s+R", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    internal static bool Collect(
        byte[] pdf,
        Dictionary<int, int> offsets,
        string catalogDict,
        List<PdfPageRef> pages)
    {
        var pagesId = int.Parse(PagesRef.Match(catalogDict).Groups[1].Value, CultureInfo.InvariantCulture);
        return CollectPages(pdf, offsets, pagesId, pages, []);
    }

    static bool CollectPages(
        byte[] pdf,
        Dictionary<int, int> offsets,
        int objectNumber,
        List<PdfPageRef> pages,
        HashSet<int> visited)
    {
        if (!visited.Add(objectNumber) || !offsets.TryGetValue(objectNumber, out var offset))
            return false;
        var dict = PdfBinaryParsing.ExtractDictionary(PdfBinaryParsing.ReadObject(pdf, offset));
        if (dict is null)
            return false;
        if (TypePage.IsMatch(dict) && !TypePages.IsMatch(dict))
        {
            pages.Add(new PdfPageRef(objectNumber, ReadPageHeight(dict)));
            return true;
        }

        return VisitKids(pdf, offsets, dict, pages, visited);
    }

    static float ReadPageHeight(string dict)
    {
        var box = MediaBox.Match(dict);
        if (box.Success && float.TryParse(box.Groups[4].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var top))
            return top;
        return 792f;
    }

    static bool VisitKids(
        byte[] pdf,
        Dictionary<int, int> offsets,
        string dict,
        List<PdfPageRef> pages,
        HashSet<int> visited)
    {
        var kids = dict.IndexOf("/Kids", StringComparison.Ordinal);
        if (kids < 0)
            return false;
        var open = dict.IndexOf('[', kids);
        var close = open < 0 ? -1 : dict.IndexOf(']', open);
        if (open < 0 || close < 0)
            return false;
        foreach (Match match in KidsRefs.Matches(dict[open..close]))
        {
            var child = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            if (!CollectPages(pdf, offsets, child, pages, visited))
                return false;
        }

        return true;
    }
}