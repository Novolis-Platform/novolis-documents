using Novolis.Documents.Layout;
using SkiaSharp;

namespace Novolis.Documents.Skia;

internal static class SkiaPagedColumnsPainter
{
    internal static void Draw(
        SKCanvas canvas,
        PagedDocument document,
        ColumnsBlock columns,
        SKTypeface typeface,
        SKTypeface boldTypeface,
        SKTypeface monoTypeface,
        SkiaTextMeasurer measurer,
        float x,
        float y,
        float width)
    {
        if (columns.Columns.Count == 0)
            return;

        var colWidths = SkiaPagedColumnWidths.Compute(columns, width);
        float cx = x;
        for (var i = 0; i < columns.Columns.Count; i++)
        {
            float cy = y;
            foreach (var child in columns.Columns[i])
            {
                DocumentPdf.DrawBlock(canvas, document, child, typeface, boldTypeface, monoTypeface, measurer, cx, cy, colWidths[i]);
                cy += SkiaPagedBlockMeasure.HeightAfter(document, child, colWidths[i], measurer);
            }

            cx += colWidths[i] + System.Math.Max(0f, columns.GapPt);
        }
    }
}

internal static class SkiaPagedColumnWidths
{
    internal static float[] Compute(ColumnsBlock columns, float width)
    {
        var usable = UsableWidth(columns, width);
        var fractions = columns.Fractions;
        return fractions is null || fractions.Count != columns.Columns.Count
            ? Equal(columns.Columns.Count, usable)
            : FromFractions(columns.Columns.Count, fractions, usable);
    }

    static float UsableWidth(ColumnsBlock columns, float width)
    {
        var gap = System.Math.Max(0f, columns.GapPt);
        return System.Math.Max(0f, width - gap * (columns.Columns.Count - 1));
    }

    static float[] Equal(int count, float usable)
    {
        var colWidths = new float[count];
        var each = usable / count;
        for (var i = 0; i < colWidths.Length; i++)
            colWidths[i] = each;
        return colWidths;
    }

    static float[] FromFractions(int count, IReadOnlyList<float> fractions, float usable)
    {
        var colWidths = new float[count];
        var sum = FractionSum(fractions);
        for (var i = 0; i < colWidths.Length; i++)
            colWidths[i] = usable * System.Math.Max(0f, fractions[i]) / sum;
        return colWidths;
    }

    static float FractionSum(IReadOnlyList<float> fractions)
    {
        float sum = 0f;
        for (var i = 0; i < fractions.Count; i++)
            sum += System.Math.Max(0f, fractions[i]);
        return sum <= 0f ? 1f : sum;
    }
}

internal static class SkiaPagedBlockMeasure
{
    internal static float HeightAfter(
        PagedDocument document,
        IBlock child,
        float colWidth,
        SkiaTextMeasurer measurer)
    {
        var h = BlockHeight(document, child, colWidth, measurer);
        var spacing = child is HeadingBlock hb
            ? (hb.Level == 1
                ? document.Typography.AfterLevel1SpacingPt
                : document.Typography.AfterHeadingSpacingPt)
            : document.Typography.ParagraphSpacingPt;
        return h + spacing;
    }

    internal static float BlockHeight(
        PagedDocument document,
        IBlock child,
        float colWidth,
        SkiaTextMeasurer measurer) =>
        child switch
        {
            ImageBlock img => img.HeightPt,
            HeadingBlock heading => measurer.MeasureHeight(heading.Text, colWidth,
                new TextStyle(document.Typography.BodyFontFamily,
                    HeadingSize(document, heading.Level),
                    document.Typography.LineHeight,
                    Bold: true)),
            ParagraphBlock p => measurer.MeasureHeight(p.Text, colWidth,
                new TextStyle(document.Typography.BodyFontFamily, document.Typography.BodyFontSizePt,
                    document.Typography.LineHeight)),
            TableBlock t => SkiaPagedTableMeasurer.MeasureDrawn(document, t, colWidth, measurer),
            _ => document.Typography.BodyFontSizePt,
        };

    static float HeadingSize(PagedDocument document, int level) => level switch
    {
        1 => document.Typography.H1SizePt,
        2 => document.Typography.H2SizePt,
        3 => document.Typography.H3SizePt,
        _ => document.Typography.H4SizePt,
    };
}

internal static class SkiaPagedTableMeasurer
{
    internal static float MeasureDrawn(
        PagedDocument document,
        TableBlock table,
        float width,
        SkiaTextMeasurer measurer)
    {
        var spec = SkiaPagedTableLayoutBuilder.Build(document, table, width);
        if (spec.Columns <= 0)
            return 0f;

        var style = new TextStyle(document.Typography.BodyFontFamily, spec.FontSize, document.Typography.LineHeight);
        float total = 0f;
        if (table.ShowHeader && table.Headers.Count > 0)
            total += MeasureRow(table.Headers, spec, style, measurer);
        foreach (var row in table.Rows)
            total += MeasureRow(row, spec, style, measurer);
        return total;
    }

    static float MeasureRow(
        IReadOnlyList<string> cells,
        SkiaPagedTableLayoutSpec spec,
        TextStyle style,
        SkiaTextMeasurer measurer)
    {
        float max = style.FontSizePt * style.LineHeight;
        for (var c = 0; c < spec.Columns; c++)
        {
            var text = c < cells.Count ? cells[c] : string.Empty;
            var tw = System.Math.Max(8f, spec.ColWidths[c] - spec.Padding * 2f);
            max = System.Math.Max(max, measurer.MeasureHeight(text, tw, style));
        }

        return max + spec.Padding * 2f;
    }
}