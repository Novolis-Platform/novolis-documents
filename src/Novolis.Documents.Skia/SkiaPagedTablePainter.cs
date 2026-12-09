using Novolis.Documents.Layout;
using SkiaSharp;

namespace Novolis.Documents.Skia;

internal static class SkiaPagedTablePainter
{
    internal static void Draw(
        SKCanvas canvas,
        PagedDocument document,
        TableBlock table,
        SKTypeface typeface,
        SKTypeface boldTypeface,
        float x,
        float y,
        float width)
    {
        var spec = SkiaPagedTableLayoutBuilder.Build(document, table, width);
        if (spec.Columns <= 0)
            return;

        var context = new SkiaPagedTableDrawContext(
            canvas,
            document,
            table,
            spec,
            x,
            y,
            width);
        context.DrawAll(typeface, boldTypeface);
    }
}

internal readonly record struct SkiaPagedTableLayoutSpec(
    int Columns,
    float Padding,
    float FontSize,
    float LineHeight,
    float[] ColWidths,
    IReadOnlyList<CellAlign>? Aligns);

internal static class SkiaPagedTableLayoutBuilder
{
    internal static SkiaPagedTableLayoutSpec Build(PagedDocument document, TableBlock table, float width)
    {
        var columns = table.Headers.Count;
        foreach (var row in table.Rows)
            columns = System.Math.Max(columns, row.Count);
        var typography = document.Typography;
        return new SkiaPagedTableLayoutSpec(
            columns,
            typography.TableCellPaddingPt,
            typography.EffectiveTableFontSizePt,
            typography.LineHeight,
            DocumentFractionWidths.Resolve(table.ColumnWidths, columns, width),
            table.ColumnAlignments);
    }
}

internal sealed class SkiaPagedTableDrawContext
{
    readonly SKCanvas _canvas;
    readonly PagedDocument _document;
    readonly TableBlock _table;
    readonly SkiaPagedTableLayoutSpec _spec;
    readonly float _x;
    readonly float _y;
    readonly float _width;
    float _yy;

    internal SkiaPagedTableDrawContext(
        SKCanvas canvas,
        PagedDocument document,
        TableBlock table,
        SkiaPagedTableLayoutSpec spec,
        float x,
        float y,
        float width)
    {
        _canvas = canvas;
        _document = document;
        _table = table;
        _spec = spec;
        _x = x;
        _y = y;
        _width = width;
        _yy = y;
    }

    internal void DrawAll(SKTypeface typeface, SKTypeface boldTypeface)
    {
        using var paint = new SKPaint { IsAntialias = true, Color = SKColors.Black };
        using var rule = new SKPaint
        {
            IsAntialias = true,
            Color = new SKColor(0x33, 0x33, 0x33),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = _document.Typography.TableRuleStrokePt,
        };
        using var headerFill = new SKPaint
        {
            IsAntialias = true,
            Color = new SKColor(0xEF, 0xF1, 0xF4),
            Style = SKPaintStyle.Fill,
        };
        using var bodyFont = SkiaFontLoader.CreatePrintFont(typeface, _spec.FontSize);
        using var headerFont = SkiaFontLoader.CreatePrintFont(boldTypeface, _spec.FontSize);

        if (_table.RuleStyle == TableRuleStyle.Horizontal)
            _canvas.DrawLine(_x, _y, _x + _width, _y, rule);

        if (_table.ShowHeader && _table.Headers.Count > 0)
            SkiaPagedTableRowPainter.Draw(
                _canvas, _table, _spec, paint, rule, headerFill, headerFont, _table.Headers,
                header: true, ref _yy, _x, _width);

        foreach (var row in _table.Rows)
            SkiaPagedTableRowPainter.Draw(
                _canvas, _table, _spec, paint, rule, headerFill, bodyFont, row,
                header: false, ref _yy, _x, _width);
    }
}

internal static class SkiaPagedTableRowPainter
{
    internal static void Draw(
        SKCanvas canvas,
        TableBlock table,
        SkiaPagedTableLayoutSpec spec,
        SKPaint paint,
        SKPaint rule,
        SKPaint headerFill,
        SKFont font,
        IReadOnlyList<string> cells,
        bool header,
        ref float yy,
        float x,
        float width)
    {
        var rowH = MeasureRowHeight(font, spec, cells);
        var cellY = yy;
        if (header && table.HeaderBackground)
            canvas.DrawRect(x, cellY, width, rowH, headerFill);
        if (table.RuleStyle == TableRuleStyle.Grid)
            DrawGridCells(canvas, rule, spec, cellY, rowH, x);
            DrawCellText(canvas, spec, paint, font, cells, cellY, x);
        yy += rowH;
        if (table.RuleStyle == TableRuleStyle.Horizontal)
            canvas.DrawLine(x, yy, x + width, yy, rule);
    }

    static float MeasureRowHeight(SKFont font, SkiaPagedTableLayoutSpec spec, IReadOnlyList<string> cells)
    {
        float rowH = spec.FontSize * spec.LineHeight;
        for (var c = 0; c < spec.Columns; c++)
        {
            var text = c < cells.Count ? cells[c] : string.Empty;
            var textWidth = System.Math.Max(8f, spec.ColWidths[c] - spec.Padding * 2f);
            var lines = DocumentPdf.WrapLines(text, font, textWidth);
            rowH = System.Math.Max(rowH, lines.Count * spec.FontSize * spec.LineHeight);
        }

        return rowH + spec.Padding * 2f;
    }

    static void DrawGridCells(SKCanvas canvas, SKPaint rule, SkiaPagedTableLayoutSpec spec, float cellY, float rowH, float x)
    {
        float cellX = x;
        for (var c = 0; c < spec.Columns; c++)
        {
            canvas.DrawRect(cellX, cellY, spec.ColWidths[c], rowH, rule);
            cellX += spec.ColWidths[c];
        }
    }

    static void DrawCellText(
        SKCanvas canvas,
        SkiaPagedTableLayoutSpec spec,
        SKPaint paint,
        SKFont font,
        IReadOnlyList<string> cells,
        float cellY,
        float x)
    {
        float textCellX = x;
        for (var c = 0; c < spec.Columns; c++)
        {
            SkiaPagedTableCellText.Draw(
                canvas, spec, paint, font, cells, cellY, textCellX, c);
            textCellX += spec.ColWidths[c];
        }
    }
}

internal static class SkiaPagedTableCellText
{
    internal static void Draw(
        SKCanvas canvas,
        SkiaPagedTableLayoutSpec spec,
        SKPaint paint,
        SKFont font,
        IReadOnlyList<string> cells,
        float cellY,
        float textCellX,
        int columnIndex)
    {
        var text = columnIndex < cells.Count ? cells[columnIndex] : string.Empty;
        var colW = spec.ColWidths[columnIndex];
        var align = SkiaPagedTableAlign.At(spec.Aligns, columnIndex);
        var lines = DocumentPdf.WrapLines(
            text, font, System.Math.Max(8f, colW - spec.Padding * 2f));
        var ty = cellY + spec.Padding + spec.FontSize;
        var tx = SkiaPagedTableAlign.TextX(textCellX, colW, spec.Padding, align);
        var skAlign = SkiaPagedTableAlign.ToSkia(align);
        foreach (var line in lines)
        {
            canvas.DrawText(line, tx, ty, skAlign, font, paint);
            ty += spec.FontSize * spec.LineHeight;
        }
    }
}

internal static class SkiaPagedTableAlign
{
    internal static CellAlign At(IReadOnlyList<CellAlign>? aligns, int c) =>
        aligns is { Count: > 0 } && c < aligns.Count ? aligns[c] : CellAlign.Left;

    internal static SKTextAlign ToSkia(CellAlign align) => align switch
    {
        CellAlign.Center => SKTextAlign.Center,
        CellAlign.Right => SKTextAlign.Right,
        _ => SKTextAlign.Left,
    };

    internal static float TextX(float cellX, float colW, float padding, CellAlign align) => align switch
    {
        CellAlign.Center => cellX + colW / 2f,
        CellAlign.Right => cellX + colW - padding,
        _ => cellX + padding,
    };
}