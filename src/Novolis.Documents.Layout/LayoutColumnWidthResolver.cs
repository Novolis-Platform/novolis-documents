using Novolis.Documents;
using Novolis.Math.Measure;

namespace Novolis.Documents.Layout;

internal static class LayoutColumnWidthResolver
{
    public static float[]? Resolve(
        IReadOnlyList<ColumnWidth> policies,
        IReadOnlyList<IReadOnlyList<IContent>> contents,
        float totalWidth,
        float gap,
        Document document,
        ITextMeasurer measurer,
        float autoPaddingPt = 0f)
    {
        if (policies.Count == 0 || totalWidth <= 0f)
            return policies.Count == 0 ? [] : null;
        var usable = totalWidth - gap * System.Math.Max(0, policies.Count - 1);
        if (usable <= 0f)
            return null;

        var widths = new float[policies.Count];
        var pass = new FixedPolicyPass(widths);
        if (!pass.Apply(policies, usable, out var weights, out var autoIndexes))
            return null;
        var remaining = pass.Remaining;
        if (!ApplyAutoPolicies(autoIndexes, contents, document, measurer, autoPaddingPt, widths, ref remaining))
            return null;
        DistributeWeightedRemainder(policies, widths, weights, remaining);
        return widths.All(static width => width > 0f) ? widths : null;
    }

    sealed class FixedPolicyPass(float[] widths)
    {
        public float Remaining { get; private set; }
        float Weights { get; set; }
        readonly List<int> _autoIndexes = [];

        public bool Apply(
            IReadOnlyList<ColumnWidth> policies,
            float usable,
            out float weights,
            out List<int> autoIndexes)
        {
            Remaining = usable;
            Weights = 0f;
            _autoIndexes.Clear();
            for (var i = 0; i < policies.Count; i++)
            {
                if (!Consume(policies[i], i))
                {
                    weights = 0f;
                    autoIndexes = [];
                    return false;
                }
            }

            if (Remaining < -0.01f)
            {
                weights = 0f;
                autoIndexes = [];
                return false;
            }

            Remaining = System.Math.Max(0f, Remaining);
            weights = Weights;
            autoIndexes = _autoIndexes;
            return true;
        }

        bool Consume(ColumnWidth policy, int index)
        {
            if (policy is ColumnWidth.Fixed { Points: >= 0f } fixedWidth)
            {
                widths[index] = fixedWidth.Points;
                Remaining -= widths[index];
                return true;
            }

            if (policy is ColumnWidth.Fixed)
                return false;

            if (policy is ColumnWidth.Auto)
            {
                _autoIndexes.Add(index);
                return true;
            }

            if (policy is ColumnWidth.Weight { Value: > 0f } weight)
            {
                Weights += weight.Value;
                return true;
            }

            return false;
        }
    }

    static bool ApplyAutoPolicies(
        List<int> autoIndexes,
        IReadOnlyList<IReadOnlyList<IContent>> contents,
        Document document,
        ITextMeasurer measurer,
        float autoPaddingPt,
        float[] widths,
        ref float remaining)
    {
        foreach (var index in autoIndexes)
            remaining -= AssignAutoColumnWidth(index, contents, document, measurer, autoPaddingPt, widths, remaining);

        if (remaining < -0.01f)
            return false;
        remaining = System.Math.Max(0f, remaining);
        return true;
    }

    static float AssignAutoColumnWidth(
        int index,
        IReadOnlyList<IReadOnlyList<IContent>> contents,
        Document document,
        ITextMeasurer measurer,
        float autoPaddingPt,
        float[] widths,
        float remaining)
    {
        var natural = document.Typography.BodyFontSizePt;
        foreach (var content in contents.ElementAtOrDefault(index) ?? [])
            natural = System.Math.Max(natural, SectionPaginator.MeasureNaturalWidth(document, content, measurer));
        widths[index] = System.Math.Min(natural + autoPaddingPt, remaining);
        return widths[index];
    }

    static void DistributeWeightedRemainder(
        IReadOnlyList<ColumnWidth> policies,
        float[] widths,
        float weights,
        float remaining)
    {
        if (weights > 0f)
        {
            AssignWeightShares(policies, widths, weights, remaining);
            return;
        }

        if (remaining <= 0f)
            return;

        FillUnsetWidths(widths, remaining);
    }

    static void AssignWeightShares(
        IReadOnlyList<ColumnWidth> policies,
        float[] widths,
        float weights,
        float remaining)
    {
        for (var i = 0; i < policies.Count; i++)
        {
            if (policies[i] is ColumnWidth.Weight weight)
                widths[i] = remaining * weight.Value / weights;
        }
    }

    static void FillUnsetWidths(float[] widths, float remaining)
    {
        var count = CountUnsetWidths(widths);
        if (count == 0)
            AddRemainingToLast(widths, remaining);
        else
            DistributeEqualUnset(widths, remaining, count);
    }

    static int CountUnsetWidths(float[] widths)
    {
        var count = 0;
        foreach (var width in widths)
        {
            if (width <= 0f)
                count++;
        }

        return count;
    }

    static void AddRemainingToLast(float[] widths, float remaining) => widths[^1] += remaining;

    static void DistributeEqualUnset(float[] widths, float remaining, int count)
    {
        var equal = remaining / count;
        for (var i = 0; i < widths.Length; i++)
        {
            if (widths[i] <= 0f)
                widths[i] = equal;
        }
    }
}