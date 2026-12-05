using Novolis.Documents;
using Novolis.Math.Measure;

namespace Novolis.Documents.Layout;

internal static class DocumentTablePlacement
{
    internal static void PlaceTable(
        TableBlock table,
        PagedDocument document,
        ITextMeasurer measurer,
        float width,
        float contentHeight,
        ref float y,
        List<PlacedBlock> blocks,
        Action flush)
    {
        var columns = DocumentPaginator.ColumnCount(table);
        if (columns == 0)
            return;

        var typography = document.Typography;
        var padding = typography.TableCellPaddingPt;
        var style = DocumentPaginator.TableStyle(typography);
        var colWidths = DocumentFractionWidths.Resolve(table.ColumnWidths, columns, width);
        var showHeader = table.ShowHeader && table.Headers.Count > 0;
        var headerHeight = showHeader
            ? DocumentPaginator.MeasureTableRow(table.Headers, columns, colWidths, padding, style, measurer)
            : 0f;

        var rowIndex = 0;
        var placedAnySlice = false;
        while (TryAdvanceTablePlacement(
                   table, columns, colWidths, padding, style, measurer, typography,
                   showHeader, headerHeight, contentHeight, ref y, blocks, flush,
                   ref rowIndex, ref placedAnySlice))
        {
        }
    }

    static bool TryAdvanceTablePlacement(
        TableBlock table,
        int columns,
        float[] colWidths,
        float padding,
        TextStyle style,
        ITextMeasurer measurer,
        Typography typography,
        bool showHeader,
        float headerHeight,
        float contentHeight,
        ref float y,
        List<PlacedBlock> blocks,
        Action flush,
        ref int rowIndex,
        ref bool placedAnySlice)
    {
        if (rowIndex >= table.Rows.Count && (placedAnySlice || !showHeader || table.Rows.Count != 0))
            return false;

        var includeHeader = ShouldIncludeTableHeader(showHeader, placedAnySlice, table.RepeatHeaderOnPageBreak);
        var used = includeHeader ? headerHeight : 0f;
        if (y + used > contentHeight && blocks.Count > 0)
        {
            flush();
            includeHeader = ShouldIncludeTableHeader(showHeader, placedAnySlice, table.RepeatHeaderOnPageBreak);
            used = includeHeader ? headerHeight : 0f;
        }

        if (!TryCollectTableSliceRows(
                table, columns, colWidths, padding, style, measurer,
                contentHeight, ref y, blocks, flush, ref rowIndex,
                ref includeHeader, ref used, headerHeight, placedAnySlice,
                out var sliceRows))
            return true;

        if (ShouldDeferEmptyTableSlice(sliceRows, includeHeader, table, blocks, ref rowIndex))
            return true;

        EmitTableSlice(table, typography, blocks, ref y, includeHeader, used, sliceRows);
        placedAnySlice = true;
        if (rowIndex < table.Rows.Count)
            flush();
        return rowIndex < table.Rows.Count || (!placedAnySlice && showHeader && table.Rows.Count == 0);
    }

    static bool ShouldDeferEmptyTableSlice(
        List<IReadOnlyList<string>> sliceRows,
        bool includeHeader,
        TableBlock table,
        List<PlacedBlock> blocks,
        ref int rowIndex)
    {
        if (sliceRows.Count == 0 && !(includeHeader && table.Rows.Count == 0))
        {
            if (blocks.Count > 0)
                return true;
            if (!includeHeader)
                rowIndex = table.Rows.Count;
        }

        return false;
    }

    static bool ShouldIncludeTableHeader(bool showHeader, bool placedAnySlice, bool repeatOnPageBreak) =>
        showHeader && (!placedAnySlice || repeatOnPageBreak);

    static bool TryCollectTableSliceRows(
        TableBlock table,
        int columns,
        float[] colWidths,
        float padding,
        TextStyle style,
        ITextMeasurer measurer,
        float contentHeight,
        ref float y,
        List<PlacedBlock> blocks,
        Action flush,
        ref int rowIndex,
        ref bool includeHeader,
        ref float used,
        float headerHeight,
        bool placedAnySlice,
        out List<IReadOnlyList<string>> sliceRows)
    {
        sliceRows = [];
        while (rowIndex < table.Rows.Count)
        {
            var rowH = DocumentPaginator.MeasureTableRow(table.Rows[rowIndex], columns, colWidths, padding, style, measurer);
            var remaining = contentHeight - y;
            if (used + rowH > remaining && sliceRows.Count > 0)
                break;

            if (used + rowH > remaining && sliceRows.Count == 0)
            {
                if (blocks.Count > 0)
                {
                    flush();
                    includeHeader = ShouldIncludeTableHeader(
                        table.ShowHeader && table.Headers.Count > 0,
                        placedAnySlice,
                        table.RepeatHeaderOnPageBreak);
                    used = includeHeader ? headerHeight : 0f;
                    sliceRows.Clear();
                    return false;
                }

                sliceRows.Add(table.Rows[rowIndex]);
                used += rowH;
                rowIndex++;
                break;
            }

            sliceRows.Add(table.Rows[rowIndex]);
            used += rowH;
            rowIndex++;
        }

        return true;
    }

    static void EmitTableSlice(
        TableBlock table,
        Typography typography,
        List<PlacedBlock> blocks,
        ref float y,
        bool includeHeader,
        float used,
        List<IReadOnlyList<string>> sliceRows)
    {
        var slice = new TableBlock
        {
            Headers = includeHeader ? table.Headers : [],
            Rows = sliceRows,
            ColumnWidths = table.ColumnWidths,
            ColumnAlignments = table.ColumnAlignments,
            ShowHeader = includeHeader,
            RuleStyle = table.RuleStyle,
            HeaderBackground = table.HeaderBackground,
            RepeatHeaderOnPageBreak = table.RepeatHeaderOnPageBreak,
        };
        blocks.Add(new PlacedBlock(slice, y, used));
        y += used + typography.ParagraphSpacingPt;
    }
}