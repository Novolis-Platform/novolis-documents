namespace Novolis.Documents.Layout;

internal static class DocumentFractionWidths
{
    internal static float[] Resolve(IReadOnlyList<float>? fractions, int count, float totalWidth)
    {
        if (count <= 0)
            return [];
        if (fractions is null || fractions.Count != count)
            return ResolveEqual(count, totalWidth);
        return ResolveFractions(fractions, count, totalWidth);
    }

    static float[] ResolveEqual(int count, float totalWidth)
    {
        var widths = new float[count];
        var equal = totalWidth / count;
        for (var i = 0; i < count; i++)
            widths[i] = equal;
        return widths;
    }

    static float[] ResolveFractions(IReadOnlyList<float> fractions, int count, float totalWidth)
    {
        var widths = new float[count];
        float sum = 0f;
        for (var i = 0; i < count; i++)
            sum += System.Math.Max(0f, fractions[i]);
        if (sum <= 0f)
            return ResolveEqual(count, totalWidth);

        for (var i = 0; i < count; i++)
            widths[i] = totalWidth * System.Math.Max(0f, fractions[i]) / sum;
        return widths;
    }
}