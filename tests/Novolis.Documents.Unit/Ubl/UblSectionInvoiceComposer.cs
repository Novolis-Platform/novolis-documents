using Novolis.Documents;
using Novolis.Xsd.Ubl.Lean;

namespace Novolis.Documents.Unit.Ubl;

internal static class UblSectionInvoiceComposer
{
    internal static List<ISection> BuildSections(InvoiceBase invoice, UblInvoiceLeanContext context)
    {
        var sections = new List<ISection>();
        sections.Add(BuildLetterhead(invoice, context));
        sections.Add(BuildPartyColumns(invoice));
        AppendOptionalParties(sections, invoice);
        AppendInlineReferences(sections, invoice);
        UblInvoiceDocumentMapper.AddReferenceSections(sections, invoice);
        UblInvoiceDocumentMapper.AddDeliverySection(sections, invoice);
        AppendNotes(sections, invoice);
        sections.Add(UblInvoiceDocumentMapper.BuildLineTable(invoice, context.Currency));
        UblInvoiceDocumentMapper.AddAdjustmentSection(sections, invoice, context.Currency);
        UblInvoiceDocumentMapper.AddTaxSection(sections, invoice, context.Currency);
        sections.Add(BuildPaymentColumns(invoice, context));
        UblInvoiceDocumentMapper.AddSupportingDocumentSection(sections, invoice);
        return sections;
    }

    static ColumnsSection BuildLetterhead(InvoiceBase invoice, UblInvoiceLeanContext context)
    {
        var titleContents = new List<IContent>
        {
            new Heading(context.IsCreditNote ? "CREDIT NOTE" : "INVOICE", 2),
            new Text(context.SupplierName),
        };
        var metadataContents = new List<IContent>
        {
            new KeyValue("No.", context.InvoiceId),
            new KeyValue("Issued", UblInvoiceFormatting.FormatDate(invoice.IssueDate)),
            new KeyValue("Due", invoice.DueDate is { } due ? UblInvoiceFormatting.FormatDate(due) : "On receipt"),
            new KeyValue("Currency", context.Currency),
        };
        var letterhead = new List<Column>();
        if (!string.IsNullOrWhiteSpace(context.Logo) && File.Exists(context.Logo))
            letterhead.Add(new Column([new Image(context.Logo, 40f, 40f)], new ColumnWidth.Weight(1f)));
        letterhead.Add(new Column(titleContents, new ColumnWidth.Weight(5f)));
        letterhead.Add(new Column(metadataContents, new ColumnWidth.Weight(4f)));
        return new ColumnsSection(letterhead, 12f);
    }

    static ColumnsSection BuildPartyColumns(InvoiceBase invoice) =>
        new(
            [
                new Column(
                    [
                        new Heading("Supplier", 3),
                        new Text(UblInvoiceDocumentMapper.FormatParty(invoice.AccountingSupplierParty.Party)),
                    ],
                    new ColumnWidth.Weight(1f)),
                new Column(
                    [
                        new Heading("Bill to", 3),
                        new Text(UblSectionPartyFormatting.FormatParty(invoice.AccountingCustomerParty.Party)),
                    ],
                    new ColumnWidth.Weight(1f)),
            ],
            20f);

    static void AppendOptionalParties(List<ISection> sections, InvoiceBase invoice)
    {
        if (invoice.PayeeParty is { } payee)
            sections.Add(new Section([new Heading("Payee", 3),                 new Text(UblInvoiceDocumentMapper.FormatParty(payee))]));
        if (invoice.TaxRepresentativeParty is { } taxRepresentative)
            sections.Add(new Section([
                new Heading("Tax representative", 3),
                new Text(UblInvoiceDocumentMapper.FormatParty(taxRepresentative)),
            ]));
    }

    static void AppendInlineReferences(List<ISection> sections, InvoiceBase invoice)
    {
        var references = new List<IContent>();
        if (invoice.OrderReference?.ID is { Value: { Length: > 0 } orderId })
            references.Add(new KeyValue("Order", orderId));
        if (invoice.InvoicePeriod is { Count: > 0 } periods)
        {
            var period = periods[0];
            var start = period.StartDate is { } startDate ? UblInvoiceFormatting.FormatDate(startDate) : "…";
            var end = period.EndDate is { } endDate ? UblInvoiceFormatting.FormatDate(endDate) : "…";
            references.Add(new KeyValue("Period", $"{start} – {end}"));
        }

        if (references.Count > 0)
            sections.Add(new Section(references));
    }

    static void AppendNotes(List<ISection> sections, InvoiceBase invoice)
    {
        foreach (var note in invoice.Note ?? [])
        {
            if (!string.IsNullOrWhiteSpace(note.Value))
                sections.Add(new Section([new Text(note.Value)]));
        }
    }

    static ColumnsSection BuildPaymentColumns(InvoiceBase invoice, UblInvoiceLeanContext context) =>
        new(
            [
                new Column(
                    [
                        new Heading("Payment", 3),
                        new Text(UblPaymentBodyBuilder.Build(invoice, context.Currency)),
                    ],
                    new ColumnWidth.Weight(58f)),
                new Column(
                    UblInvoiceDocumentMapper.BuildSummaryContents(invoice, context.Currency),
                    new ColumnWidth.Weight(42f)),
            ],
            22f);
}