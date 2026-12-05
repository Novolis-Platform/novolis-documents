using System.Text;
using Novolis.Xsd.Ubl.Lean;

namespace Novolis.Documents.Unit.Ubl;

internal static class UblPaymentBodyBuilder
{
    internal static string Build(InvoiceBase invoice, string currency)
    {
        var result = new StringBuilder();
        AppendAmountDue(result, invoice, currency);
        AppendDueDate(result, invoice);
        AppendPaymentMeans(result, invoice);
        AppendPaymentTerms(result, invoice);
        return result.Length == 0 ? "Pay as agreed." : result.ToString().TrimEnd();
    }

    static void AppendAmountDue(StringBuilder result, InvoiceBase invoice, string currency)
    {
        var amount = invoice.LegalMonetaryTotal.PayableAmount;
        var payable = UblInvoiceFormatting.Money(
            amount.Value,
            amount.currencyID ?? currency);
        result.AppendLine($"Amount due: {payable}");
    }

    static void AppendDueDate(StringBuilder result, InvoiceBase invoice)
    {
        if (invoice.DueDate is { } due)
            result.AppendLine($"Due date: {UblInvoiceFormatting.FormatDate(due)}");
        else if (invoice.PaymentMeans?.FirstOrDefault()?.PaymentDueDate is { } paymentDue)
            result.AppendLine($"Due date: {UblInvoiceFormatting.FormatDate(paymentDue)}");
        else
            result.AppendLine("Due on receipt");
    }

    static void AppendPaymentMeans(StringBuilder result, InvoiceBase invoice)
    {
        foreach (var means in invoice.PaymentMeans ?? [])
        {
            var account = means.PayeeFinancialAccount;
            if (account?.ID?.Value is { Length: > 0 } iban)
                result.AppendLine($"Account / IBAN: {iban}");
            if (account?.Name?.Value is { Length: > 0 } accountName)
                result.AppendLine($"Account name: {accountName}");
            foreach (var paymentId in means.PaymentID ?? [])
            {
                if (!string.IsNullOrWhiteSpace(paymentId.Value))
                    result.AppendLine($"Payment reference: {paymentId.Value}");
            }
        }
    }

    static void AppendPaymentTerms(StringBuilder result, InvoiceBase invoice)
    {
        foreach (var terms in invoice.PaymentTerms ?? [])
        {
            foreach (var note in terms.Note ?? [])
            {
                if (!string.IsNullOrWhiteSpace(note.Value))
                    result.AppendLine(note.Value);
            }
        }
    }
}