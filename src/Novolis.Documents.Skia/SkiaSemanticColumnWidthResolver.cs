using Novolis.Documents;

namespace Novolis.Documents.Skia;

internal static class SkiaSemanticColumnWidthResolver
{
    internal static float[]? Resolve(
        IReadOnlyList<ColumnWidth> policies,
        IReadOnlyList<IReadOnlyList<IContent>> contents,
        float totalWidth,
        float gap,
        Document document,
        SkiaTextMeasurer measurer,
        float autoPaddingPt,
        Func<Document, IContent, SkiaTextMeasurer, float> measureNatural)
    {
        if (policies.Count == 0)
            return [];
        var usable = totalWidth - gap * System.Math.Max(0, policies.Count - 1);
        if (usable <= 0f)
            return null;
        var widths = new float[policies.Count];
        var pass = new FixedPolicyPass(widths);
        if (!pass.Apply(policies, usable, out var weights, out var autos, out var weightedColumns))
            return null;
        var remaining = pass.Remaining;
        if (!SkiaAutoColumnWidths.TryApply(
                autos, contents, document, measurer, autoPaddingPt, widths,
                ref remaining, weights, weightedColumns, measureNatural))
            return null;
        SkiaWeightColumnRemainder.Distribute(policies, widths, weights, remaining);
        return widths.All(static value => value > 0f) ? widths : null;
    }

    sealed class FixedPolicyPass(float[] widths)
    {
        public float Remaining { get; private set; }

        public bool Apply(
            IReadOnlyList<ColumnWidth> policies,
            float usable,
            out float weights,
            out List<int> autos,
            out int weightedColumns)
        {
            Remaining = usable;
            weights = 0f;
            weightedColumns = 0;
            autos = [];
            for (var i = 0; i < policies.Count; i++)
            {
                if (!Consume(policies[i], i, ref weights, ref weightedColumns, autos))
                    return false;
            }

            if (Remaining < -0.01f)
                return false;
            Remaining = System.Math.Max(0f, Remaining);
            return true;
        }

        bool Consume(ColumnWidth policy, int index, ref float weights, ref int weightedColumns, List<int> autos)
        {
            if (policy is ColumnWidth.Fixed { Points: > 0f } fixedWidth)
            {
                widths[index] = fixedWidth.Points;
                Remaining -= widths[index];
                return true;
            }

            if (policy is ColumnWidth.Fixed)
                return false;

            if (policy is ColumnWidth.Auto)
            {
                autos.Add(index);
                return true;
            }

            if (policy is ColumnWidth.Weight { Value: > 0f } weight)
            {
                weights += weight.Value;
                weightedColumns++;
                return true;
            }

            return false;
        }
    }
}

internal static class SkiaAutoColumnWidths
{
    internal static bool TryApply(
        List<int> autos,
        IReadOnlyList<IReadOnlyList<IContent>> contents,
        Document document,
        SkiaTextMeasurer measurer,
        float autoPaddingPt,
        float[] widths,
        ref float remaining,
        float weights,
        int weightedColumns,
        Func<Document, IContent, SkiaTextMeasurer, float> measureNatural)
    {
        if (autos.Count == 0)
            return true;

        var autoBudget = weights > 0f
            ? remaining - weightedColumns * 0.01f
            : remaining;
        if (autoBudget <= 0f)
            return false;

        var desired = ComputeDesired(autos, contents, document, measurer, autoPaddingPt, measureNatural);
        SkiaAutoWidthScaler.Apply(autos, widths, desired, autoBudget, ref remaining);
        if (remaining < -0.01f)
            return false;
        remaining = System.Math.Max(0f, remaining);
        return true;
    }

    static float[] ComputeDesired(
        List<int> autos,
        IReadOnlyList<IReadOnlyList<IContent>> contents,
        Document document,
        SkiaTextMeasurer measurer,
        float autoPaddingPt,
        Func<Document, IContent, SkiaTextMeasurer, float> measureNatural)
    {
        var desired = new float[autos.Count];
        for (var autoIndex = 0; autoIndex < autos.Count; autoIndex++)
        {
            var policyIndex = autos[autoIndex];
            var natural = document.Typography.BodyFontSizePt;
            foreach (var item in contents.ElementAtOrDefault(policyIndex) ?? [])
                natural = System.Math.Max(natural, measureNatural(document, item, measurer));
            desired[autoIndex] = natural + autoPaddingPt;
        }

        return desired;
    }

}

internal static class SkiaAutoWidthScaler
{
    internal static void Apply(
        List<int> autos,
        float[] widths,
        float[] desired,
        float autoBudget,
        ref float remaining)
    {
        var scale = ComputeScale(desired, autoBudget);
        for (var autoIndex = 0; autoIndex < autos.Count; autoIndex++)
            ApplyOne(autos, autoIndex, widths, desired, scale, ref remaining);
    }

    static float ComputeScale(float[] desired, float autoBudget)
    {
        var desiredTotal = desired.Sum();
        return desiredTotal > autoBudget ? autoBudget / desiredTotal : 1f;
    }

    static void ApplyOne(
        List<int> autos,
        int autoIndex,
        float[] widths,
        float[] desired,
        float scale,
        ref float remaining)
    {
        var policyIndex = autos[autoIndex];
        widths[policyIndex] = System.Math.Max(0.01f, desired[autoIndex] * scale);
        remaining -= widths[policyIndex];
    }
}

internal static class SkiaWeightColumnRemainder
{
    internal static void Distribute(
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

        FillUnsetColumns(widths, remaining);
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

    static void FillUnsetColumns(float[] widths, float remaining)
    {
        var empty = widths.Count(static value => value <= 0f);
        if (empty <= 0)
            return;

        var each = remaining / empty;
        for (var i = 0; i < widths.Length; i++)
        {
            if (widths[i] <= 0f)
                widths[i] = each;
        }
    }
}