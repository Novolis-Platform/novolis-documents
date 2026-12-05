using Novolis.Documents;
using Novolis.Xsd.Ubl.Lean;

namespace Novolis.Documents.Unit.Ubl;

internal static class UblPagedInvoiceComposer
{
    internal static List<IBlock> BuildBlocks(InvoiceBase invoice, UblInvoiceLeanContext context)
    {
        var blocks = new List<IBlock>();
        blocks.Add(BuildLetterhead(invoice, context));
        blocks.Add(BuildPartyColumns(invoice));
        AppendReferenceParagraph(blocks, invoice);
        AppendNotes(blocks, invoice);
        blocks.Add(LegacyUblInvoiceDocumentMapper.BuildLineTable(invoice, context.Currency));
        blocks.Add(BuildPaymentSummaryColumns(invoice, context));
        return blocks;
    }

    static IBlock BuildLetterhead(InvoiceBase invoice, UblInvoiceLeanContext context)
    {
        var titleStack = new List<IBlock>
        {
            new HeadingBlock { Level = 2, Text = "INVOICE" },
            new ParagraphBlock { Text = context.SupplierName },
        };
        var metaTable = BuildMetaTable(invoice, context);
        if (!string.IsNullOrWhiteSpace(context.Logo) && File.Exists(context.Logo))
        {
            return new ColumnsBlock
            {
                GapPt = 12f,
                Fractions = [0.10f, 0.48f, 0.42f],
                Columns =
                [
                    [new ImageBlock { Path = context.Logo, WidthPt = 40f, HeightPt = 40f }],
                    titleStack,
                    [metaTable],
                ],
            };
        }

        return new ColumnsBlock
        {
            GapPt = 16f,
            Fractions = [0.55f, 0.45f],
            Columns = [titleStack, [metaTable]],
        };
    }

    static TableBlock BuildMetaTable(InvoiceBase invoice, UblInvoiceLeanContext context) =>
        new()
        {
            Headers = [],
            Rows =
            [
                ["No.", context.InvoiceId],
                ["Issued", UblInvoiceFormatting.FormatDate(invoice.IssueDate)],
                [
                    "Due",
                    invoice.DueDate is { } due ? UblInvoiceFormatting.FormatDate(due) : "On receipt",
                ],
                ["Currency", context.Currency],
            ],
            ColumnWidths = [0.38f, 0.62f],
            ColumnAlignments = [CellAlign.Left, CellAlign.Right],
            ShowHeader = false,
            RuleStyle = TableRuleStyle.None,
            HeaderBackground = false,
        };

    static ColumnsBlock BuildPartyColumns(InvoiceBase invoice) =>
        new()
        {
            GapPt = 20f,
            Fractions = [0.5f, 0.5f],
            Columns =
            [
                [
                    new HeadingBlock { Level = 3, Text = "Supplier" },
                    new ParagraphBlock { Text = LegacyUblInvoiceDocumentMapper.FormatParty(invoice.AccountingSupplierParty.Party) },
                ],
                [
                    new HeadingBlock { Level = 3, Text = "Bill to" },
                    new ParagraphBlock { Text = LegacyUblInvoiceDocumentMapper.FormatParty(invoice.AccountingCustomerParty.Party) },
                ],
            ],
        };

    static void AppendReferenceParagraph(List<IBlock> blocks, InvoiceBase invoice)
    {
        var refs = new List<string>();
        if (invoice.OrderReference?.ID is { Value: { Length: > 0 } orderId })
            refs.Add($"Order {orderId}");
        if (invoice.InvoicePeriod is { Count: > 0 } periods)
        {
            var p = periods[0];
            var start = p.StartDate is { } s ? UblInvoiceFormatting.FormatDate(s) : "…";
            var end = p.EndDate is { } e ? UblInvoiceFormatting.FormatDate(e) : "…";
            refs.Add($"Period {start} – {end}");
        }

        if (refs.Count > 0)
            blocks.Add(new ParagraphBlock { Text = string.Join("  ·  ", refs) });
    }

    static void AppendNotes(List<IBlock> blocks, InvoiceBase invoice)
    {
        foreach (var note in invoice.Note ?? [])
        {
            if (!string.IsNullOrWhiteSpace(note.Value))
                blocks.Add(new ParagraphBlock { Text = note.Value });
        }
    }

    static ColumnsBlock BuildPaymentSummaryColumns(InvoiceBase invoice, UblInvoiceLeanContext context) =>
        new()
        {
            GapPt = 22f,
            Fractions = [0.58f, 0.42f],
            Columns =
            [
                [
                    new HeadingBlock { Level = 3, Text = "Payment" },
                    new ParagraphBlock { Text = UblPaymentBodyBuilder.Build(invoice, context.Currency) },
                ],
                [LegacyUblInvoiceDocumentMapper.BuildSummaryTable(invoice, context.Currency)],
            ],
        };
}