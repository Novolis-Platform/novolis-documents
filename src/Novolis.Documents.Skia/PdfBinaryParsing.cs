using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Novolis.Documents.Skia;

internal static class PdfBinaryParsing
{
    internal static int SkipWhitespace(byte[] pdf, int position)
    {
        while (position < pdf.Length && pdf[position] is (byte)' ' or (byte)'\n' or (byte)'\r' or (byte)'\t')
            position++;
        return position;
    }

    internal static bool TryReadInt(byte[] pdf, int position, out int value, out int next)
    {
        position = SkipWhitespace(pdf, position);
        var start = position;
        while (position < pdf.Length && pdf[position] is >= (byte)'0' and <= (byte)'9')
            position++;
        if (position == start)
        {
            value = 0;
            next = position;
            return false;
        }

        value = int.Parse(Encoding.ASCII.GetString(pdf, start, position - start), CultureInfo.InvariantCulture);
        next = position;
        return true;
    }

    internal static bool StartsWith(byte[] pdf, int position, ReadOnlySpan<byte> token) =>
        position >= 0 && position + token.Length <= pdf.Length && pdf.AsSpan(position, token.Length).SequenceEqual(token);

    internal static int LastIndexOf(byte[] pdf, ReadOnlySpan<byte> token)
    {
        for (var i = pdf.Length - token.Length; i >= 0; i--)
        {
            if (pdf.AsSpan(i, token.Length).SequenceEqual(token))
                return i;
        }

        return -1;
    }

    internal static string ReadObject(byte[] pdf, int offset)
    {
        var end = IndexOf(pdf, "endobj"u8, offset);
        if (end < 0)
            return string.Empty;
        return Encoding.Latin1.GetString(pdf, offset, end - offset);
    }

    internal static string? ExtractDictionary(string text)
    {
        var start = text.IndexOf("<<", StringComparison.Ordinal);
        if (start < 0)
            return null;
        var depth = 0;
        for (var i = start; i < text.Length - 1; i++)
        {
            if (text[i] == '<' && text[i + 1] == '<')
            {
                depth++;
                i++;
                continue;
            }

            if (text[i] == '>' && text[i + 1] == '>')
            {
                depth--;
                i++;
                if (depth == 0)
                    return text[start..(i + 1)];
            }
        }

        return null;
    }

    internal static string? ReadDictionary(byte[] pdf, int position)
    {
        var text = Encoding.Latin1.GetString(pdf, position, pdf.Length - position);
        return ExtractDictionary(text);
    }

    internal static bool TryMatch(string text, string pattern, out string value)
    {
        var match = Regex.Match(text, pattern, RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            value = string.Empty;
            return false;
        }

        value = match.Groups[1].Value;
        return true;
    }

    static int IndexOf(byte[] pdf, ReadOnlySpan<byte> token, int start)
    {
        for (var i = System.Math.Max(0, start); i <= pdf.Length - token.Length; i++)
        {
            if (pdf.AsSpan(i, token.Length).SequenceEqual(token))
                return i;
        }

        return -1;
    }
}