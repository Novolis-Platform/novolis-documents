using Novolis.Documents;
using Novolis.Math.Measure;

namespace Novolis.Documents.Layout;

internal static class SectionTableLayout
{
    internal static SectionLayoutResult LayoutTable(
        Document document,
        TableSection table,
        float width,
        float availableHeight,
        float pageHeight,
        ITextMeasurer measurer,
        bool continuation,
        float before)
    {
        if (table.Columns.Count == 0)
            return new SectionLayoutResult.Fits(new TableFragment(table, [], null, before, continuation, false));

        var columnWidths = ResolveTableColumnWidths(document, table, width, measurer);
        if (columnWidths is null)
        {
            return new SectionLayoutResult.Impossible(new LayoutFailure(
                LayoutFailureKind.InvalidColumnConfiguration,
                $"Table widths for {table.GetType().Name} cannot be resolved.",
                table.GetType(),
                width,
                availableHeight));
        }

        var header = SelectTableHeader(table, continuation);
        var headerHeight = header is null
            ? 0f
            : SectionPaginator.MeasureRow(document, header, columnWidths, table.Options.CellPaddingPt, measurer);
        var footerHeight = table.Options.Footer is { } footer
            ? SectionPaginator.MeasureRow(document, footer, columnWidths, table.Options.CellPaddingPt, measurer)
            : 0f;
        if (TableKeepTogetherNeedsFreshPage(
                table, before, headerHeight, footerHeight, columnWidths, document, measurer,
                availableHeight, pageHeight))
            return new SectionLayoutResult.NeedsNewPage();

        var used = before + (header is null ? 0f : headerHeight);
        var fragmentRows = new List<TableRow>();
        var repeated = continuation && table.Options.RepeatHeader;
        if (TrySplitTableByRows(
                document, table, width, availableHeight, pageHeight, measurer, continuation,
                columnWidths, header, headerHeight, ref used, fragmentRows, repeated,
                out var rowSplit))
            return rowSplit;

        return FinalizeTableLayout(
            table, width, availableHeight, pageHeight, continuation,
            columnWidths, header, headerHeight, footerHeight, used, fragmentRows, repeated);
    }

    static float[]? ResolveTableColumnWidths(
        Document document,
        TableSection table,
        float width,
        ITextMeasurer measurer) =>
        SectionPaginator.ResolveWidths(
            table.Columns.Select(static column => column.Width).ToArray(),
            SectionPaginator.TableContentsByColumn(table),
            width,
            0f,
            document,
            measurer,
            table.Options.CellPaddingPt * 2f);

    static TableRow? SelectTableHeader(TableSection table, bool continuation)
    {
        var sourceHeader = table.Options.ShowHeader ? table.Options.Header : null;
        return sourceHeader is not null && (!continuation || table.Options.RepeatHeader)
            ? sourceHeader
            : null;
    }

    static bool TableKeepTogetherNeedsFreshPage(
        TableSection table,
        float before,
        float headerHeight,
        float footerHeight,
        float[] columnWidths,
        Document document,
        ITextMeasurer measurer,
        float availableHeight,
        float pageHeight)
    {
        if (!table.Layout.KeepTogether)
            return false;
        var completeHeight = before
            + headerHeight
            + table.Rows.Sum(row => SectionPaginator.MeasureRow(
                document, row, columnWidths, table.Options.CellPaddingPt, measurer))
            + footerHeight;
        return completeHeight > availableHeight && completeHeight <= pageHeight;
    }

    static bool TrySplitTableByRows(
        Document document,
        TableSection table,
        float width,
        float availableHeight,
        float pageHeight,
        ITextMeasurer measurer,
        bool continuation,
        float[] columnWidths,
        TableRow? header,
        float headerHeight,
        ref float used,
        List<TableRow> fragmentRows,
        bool repeated,
        out SectionLayoutResult result)
    {
        var hasHeader = header is not null;
        var firstDataIndex = 0;
        var rows = table.Rows;
        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            if (TryHandleTableRowOverflow(
                    document, table, rows, rowIndex, width, availableHeight, pageHeight, measurer,
                    columnWidths, hasHeader, headerHeight, continuation, repeated, header,
                    ref used, fragmentRows, ref firstDataIndex, out result))
                return true;
        }

        result = null!;
        return false;
    }

    static SectionLayoutResult TableRowTooLargeFailure(
        TableSection table,
        float width,
        float pageHeight,
        float availableHeight,
        float rowHeight,
        int rowIndex) =>
        new SectionLayoutResult.Impossible(new LayoutFailure(
            LayoutFailureKind.TableRowTooLarge,
            $"Table row {rowIndex} measures {rowHeight:0.##} points, larger than the page body.",
            table.GetType(),
            width,
            pageHeight,
            rowHeight,
            rowIndex,
            origin: (table.Origin ?? new ContentOrigin()) with { BlockKind = "table-row" },
            pageBodyHeightPt: pageHeight,
            remainingHeightPt: availableHeight));

    static SectionLayoutResult EmptyFragmentTableResult(
        bool hasHeader,
        float headerHeight,
        float rowHeight,
        TableSection table,
        float width,
        float pageHeight,
        float availableHeight,
        int rowIndex)
    {
        if (hasHeader && headerHeight + rowHeight > pageHeight)
        {
            return new SectionLayoutResult.Impossible(new LayoutFailure(
                LayoutFailureKind.SectionTooLarge,
                $"Table header and row {rowIndex} cannot share an empty page.",
                table.GetType(),
                width,
                pageHeight,
                headerHeight + rowHeight,
                rowIndex,
                origin: (table.Origin ?? new ContentOrigin()) with { BlockKind = "table-row" },
                pageBodyHeightPt: pageHeight,
                remainingHeightPt: availableHeight));
        }

        return new SectionLayoutResult.NeedsNewPage();
    }

    static SectionLayoutResult BuildTableRowSplit(
        TableSection table,
        float[] columnWidths,
        List<TableRow> fragmentRows,
        TableRow? header,
        float used,
        bool continuation,
        bool repeated,
        IReadOnlyList<TableRow> rows,
        int firstDataIndex)
    {
        var tail = BuildFixedWidthTableTail(table, columnWidths, rows.Skip(firstDataIndex).ToArray());
        return new SectionLayoutResult.Split(
            new TableFragment(table, fragmentRows, header, used, continuation, repeated, columnWidths),
            tail);
    }

    static SectionLayoutResult FinalizeTableLayout(
        TableSection table,
        float width,
        float availableHeight,
        float pageHeight,
        bool continuation,
        float[] columnWidths,
        TableRow? header,
        float headerHeight,
        float footerHeight,
        float used,
        List<TableRow> fragmentRows,
        bool repeated)
    {
        if (table.Options.Footer is not { } candidate || footerHeight <= 0f)
        {
            return new SectionLayoutResult.Fits(
                new TableFragment(table, fragmentRows, header, used, continuation, repeated, columnWidths));
        }

        if (used + footerHeight <= availableHeight)
        {
            return new SectionLayoutResult.Fits(
                new TableFragment(
                    table, fragmentRows, header, used + footerHeight, continuation, repeated, columnWidths, candidate));
        }

        if (fragmentRows.Count == 0)
        {
            if (headerHeight + footerHeight > pageHeight)
            {
                return new SectionLayoutResult.Impossible(new LayoutFailure(
                    LayoutFailureKind.SectionTooLarge,
                    "Table header and footer cannot share an empty page.",
                    table.GetType(),
                    width,
                    pageHeight,
                    headerHeight + footerHeight,
                    origin: table.Origin,
                    pageBodyHeightPt: pageHeight,
                    remainingHeightPt: availableHeight));
            }

            return new SectionLayoutResult.NeedsNewPage();
        }

        var footerTail = BuildFixedWidthTableTail(
            table,
            columnWidths,
            [],
            table.Options with { ShowHeader = false, RepeatHeader = false });
        return new SectionLayoutResult.Split(
            new TableFragment(table, fragmentRows, header, used, continuation, repeated, columnWidths),
            footerTail);
    }

    static bool TryHandleTableRowOverflow(
        Document document,
        TableSection table,
        IReadOnlyList<TableRow> rows,
        int rowIndex,
        float width,
        float availableHeight,
        float pageHeight,
        ITextMeasurer measurer,
        float[] columnWidths,
        bool hasHeader,
        float headerHeight,
        bool continuation,
        bool repeated,
        TableRow? header,
        ref float used,
        List<TableRow> fragmentRows,
        ref int firstDataIndex,
        out SectionLayoutResult result)
    {
        var rowHeight = SectionPaginator.MeasureRow(
            document, rows[rowIndex], columnWidths, table.Options.CellPaddingPt, measurer);
        if (rowHeight > pageHeight)
        {
            result = TableRowTooLargeFailure(
                table, width, pageHeight, availableHeight, rowHeight, rowIndex);
            return true;
        }

        if (TryAccumulateTableRow(rows[rowIndex], rowHeight, availableHeight, ref used, fragmentRows))
        {
            firstDataIndex = rowIndex + 1;
            result = null!;
            return false;
        }

        if (fragmentRows.Count == 0)
        {
            result = EmptyFragmentTableResult(
                hasHeader, headerHeight, rowHeight, table, width, pageHeight, availableHeight, rowIndex);
            return true;
        }

        result = BuildTableRowSplit(
            table, columnWidths, fragmentRows, header, used, continuation, repeated,
            rows, firstDataIndex);
        return true;
    }

    static bool TryAccumulateTableRow(
        TableRow row,
        float rowHeight,
        float availableHeight,
        ref float used,
        List<TableRow> fragmentRows)
    {
        if (used + rowHeight > availableHeight)
            return false;
        fragmentRows.Add(row);
        used += rowHeight;
        return true;
    }

    static TableSection BuildFixedWidthTableTail(
        TableSection table,
        float[] columnWidths,
        IReadOnlyList<TableRow> rows,
        TableOptions? optionsOverride = null)
    {
        var tailColumns = table.Columns
            .Select((column, index) => new TableColumn(
                new ColumnWidth.Fixed(columnWidths[index]),
                column.Alignment))
            .ToArray();
        return new TableSection(
            tailColumns,
            rows,
            optionsOverride ?? table.Options,
            table.Layout with { SpaceBefore = 0f })
        {
            Origin = table.Origin,
        };
    }
}