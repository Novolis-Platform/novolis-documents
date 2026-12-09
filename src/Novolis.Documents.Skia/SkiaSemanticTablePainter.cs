using Novolis.Documents;
using Novolis.Documents.Layout;
using SkiaSharp;

namespace Novolis.Documents.Skia;

internal static class SkiaSemanticTablePainter
{
    internal static void DrawSection(
        SKCanvas canvas,
        Document document,
        TableSection table,
        SKTypeface typeface,
        SKTypeface boldTypeface,
        SkiaTextMeasurer measurer,
        float x,
        float y,
        float width)
    {
        var fragment = new TableFragment(
            table,
            table.Rows,
            table.Options.ShowHeader ? table.Options.Header : null,
            SemanticDocumentPdfRenderer.MeasureTable(document, table, width, measurer),
            isContinuation: false,
            hasRepeatedHeader: false,
            columnWidths: SemanticDocumentPdfRenderer.ResolveTableWidths(table, width, document, measurer),
            footer: table.Options.Footer);
        Draw(canvas, document, fragment, typeface, boldTypeface, measurer, x, y, width);
    }

    internal static void Draw(
        SKCanvas canvas,
        Document document,
        TableFragment fragment,
        SKTypeface typeface,
        SKTypeface boldTypeface,
        SkiaTextMeasurer measurer,
        float x,
        float y,
        float width)
    {
        var table = fragment.Table;
        var widths = fragment.ColumnWidths.Count == table.Columns.Count
            ? fragment.ColumnWidths.ToArray()
            : SemanticDocumentPdfRenderer.ResolveTableWidths(table, width, document, measurer);
        if (widths is null)
            return;

        var state = new SkiaSemanticTableDrawState(
            canvas, document, table, widths, measurer, x, width, y + table.Layout.SpaceBefore);
        using var resources = SkiaSemanticTableResources.Create(document, typeface, boldTypeface);
        if (fragment.Header is { } header)
            SkiaSemanticTableRowPainter.Draw(state, resources, header, header: true);
        foreach (var row in fragment.Rows)
            SkiaSemanticTableRowPainter.Draw(state, resources, row, header: false);
        if (fragment.Footer is { } footer)
            SkiaSemanticTableRowPainter.Draw(state, resources, footer, header: false);
    }
}

internal sealed class SkiaSemanticTableDrawState(
    SKCanvas canvas,
    Document document,
    TableSection table,
    float[] widths,
    SkiaTextMeasurer measurer,
    float x,
    float width,
    float yy)
{
    internal SKCanvas Canvas { get; } = canvas;
    internal Document Document { get; } = document;
    internal TableSection Table { get; } = table;
    internal float[] Widths { get; } = widths;
    internal SkiaTextMeasurer Measurer { get; } = measurer;
    internal float X { get; } = x;
    internal float Width { get; } = width;
    internal float Yy { get; set; } = yy;
    internal float Padding => Table.Options.CellPaddingPt;
}

internal sealed class SkiaSemanticTableResources : IDisposable
{
    internal SKPaint Rule { get; }
    internal SKPaint HeaderFill { get; }
    internal SKFont BodyFont { get; }
    internal SKFont HeaderFont { get; }

    SkiaSemanticTableResources(SKPaint rule, SKPaint headerFill, SKFont bodyFont, SKFont headerFont)
    {
        Rule = rule;
        HeaderFill = headerFill;
        BodyFont = bodyFont;
        HeaderFont = headerFont;
    }

    internal static SkiaSemanticTableResources Create(Document document, SKTypeface typeface, SKTypeface boldTypeface)
    {
        return new SkiaSemanticTableResources(
            new SKPaint
            {
                IsAntialias = true,
                Color = SemanticDocumentPdfRenderer.ToColor(document.Theme.TableRuleColor),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = document.Typography.TableRuleStrokePt,
            },
            new SKPaint
            {
                IsAntialias = true,
                Color = SemanticDocumentPdfRenderer.ToColor(document.Theme.TableHeaderBackground),
                Style = SKPaintStyle.Fill,
            },
            SkiaFontLoader.CreatePrintFont(typeface, document.Typography.EffectiveTableFontSizePt),
            SkiaFontLoader.CreatePrintFont(boldTypeface, document.Typography.EffectiveTableFontSizePt));
    }

    public void Dispose()
    {
        Rule.Dispose();
        HeaderFill.Dispose();
        BodyFont.Dispose();
        HeaderFont.Dispose();
    }
}

internal static class SkiaSemanticTableRowPainter
{
    internal static void Draw(
        SkiaSemanticTableDrawState state,
        SkiaSemanticTableResources resources,
        TableRow row,
        bool header)
    {
        var font = header ? resources.HeaderFont : resources.BodyFont;
        var rowHeight = SemanticDocumentPdfRenderer.MeasureRow(
            state.Document, row, state.Widths, state.Padding, state.Measurer);
        if (header && state.Table.Options.HeaderBackground)
            state.Canvas.DrawRect(state.X, state.Yy, state.Width, rowHeight, resources.HeaderFill);
        DrawCells(state, resources, header, font, row, rowHeight);
        state.Yy += rowHeight;
        if (state.Table.Options.RuleStyle == TableRuleStyle.Horizontal)
            state.Canvas.DrawLine(state.X, state.Yy, state.X + state.Width, state.Yy, resources.Rule);
    }

    static void DrawCells(
        SkiaSemanticTableDrawState state,
        SkiaSemanticTableResources resources,
        bool header,
        SKFont font,
        TableRow row,
        float rowHeight)
    {
        var cellX = state.X;
        for (var i = 0; i < state.Widths.Length; i++)
        {
            var cell = i < row.Cells.Count ? row.Cells[i] : new TableCell(string.Empty);
            if (state.Table.Options.RuleStyle == TableRuleStyle.Grid)
                state.Canvas.DrawRect(cellX, state.Yy, state.Widths[i], rowHeight, resources.Rule);
            DrawCellText(state, header, font, cell, cellX, i);
            cellX += state.Widths[i];
        }
    }

    static void DrawCellText(
        SkiaSemanticTableDrawState state,
        bool header,
        SKFont font,
        TableCell cell,
        float cellX,
        int columnIndex)
    {
        var text = SkiaSemanticTableCellText.Flatten(cell);
        var innerW = System.Math.Max(8f, state.Widths[columnIndex] - state.Padding * 2f);
        var lines = state.Measurer.WrapLines(
            text,
            innerW,
            new TextStyle(
                state.Document.Typography.BodyFontFamily,
                state.Document.Typography.EffectiveTableFontSizePt,
                state.Document.Typography.LineHeight,
                header));
        var align = state.Table.Columns[columnIndex].Alignment;
        var (textAlign, tx) = SkiaSemanticTableAlignment.Map(align, cellX, state.Widths[columnIndex], state.Padding);
        using var paint = new SKPaint
        {
            IsAntialias = true,
            Color = SemanticDocumentPdfRenderer.ToColor(state.Document.Theme.TextColor),
        };
        var ty = state.Yy + state.Padding + font.Size;
        foreach (var line in lines)
        {
            state.Canvas.DrawText(line, tx, ty, textAlign, font, paint);
            ty += font.Size * state.Document.Typography.LineHeight;
        }
    }
}

internal static class SkiaSemanticTableCellText
{
    internal static string Flatten(TableCell cell) =>
        string.Join(
            " ",
            cell.Contents.Select(static content => content switch
            {
                Text value => value.Value,
                Number value => SemanticDocumentPdfRenderer.FormatNumber(value),
                Heading value => value.Value,
                _ => string.Empty,
            }).Where(static value => !string.IsNullOrEmpty(value)));
}

internal static class SkiaSemanticTableAlignment
{
    internal static (SKTextAlign Align, float X) Map(
        HorizontalAlignment align,
        float cellX,
        float colW,
        float padding) =>
        align switch
        {
            HorizontalAlignment.Center => (SKTextAlign.Center, cellX + colW / 2f),
            HorizontalAlignment.Right => (SKTextAlign.Right, cellX + colW - padding),
            _ => (SKTextAlign.Left, cellX + padding),
        };
}