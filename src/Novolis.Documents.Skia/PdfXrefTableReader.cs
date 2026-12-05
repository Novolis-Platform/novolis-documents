namespace Novolis.Documents.Skia;

internal static class PdfXrefTableReader
{
    internal static bool ReadEntries(
        byte[] pdf,
        ref int position,
        int startId,
        int count,
        Dictionary<int, int> offsets)
    {
        for (var i = 0; i < count; i++)
        {
            if (!TryReadOne(pdf, ref position, startId + i, offsets))
                return false;
        }

        return true;
    }

    static bool TryReadOne(byte[] pdf, ref int position, int objectId, Dictionary<int, int> offsets)
    {
        position = PdfBinaryParsing.SkipWhitespace(pdf, position);
        if (position + 18 > pdf.Length)
            return false;
        if (!PdfBinaryParsing.TryReadInt(pdf, position, out var offset, out var afterOffset))
            return false;
        if (!PdfBinaryParsing.TryReadInt(pdf, afterOffset, out var generation, out var afterGen))
            return false;
        return PdfXrefEntryInUse.TryConsume(pdf, ref position, objectId, offset, generation, ref afterGen, offsets);
    }
}

internal static class PdfXrefEntryInUse
{
    internal static bool TryConsume(
        byte[] pdf,
        ref int position,
        int objectId,
        int offset,
        int generation,
        ref int afterGen,
        Dictionary<int, int> offsets)
    {
        afterGen = PdfBinaryParsing.SkipWhitespace(pdf, afterGen);
        if (afterGen >= pdf.Length)
            return false;
        if (pdf[afterGen] == (byte)'n' && generation == 0)
            offsets[objectId] = offset;
        position = afterGen + 1;
        return true;
    }
}