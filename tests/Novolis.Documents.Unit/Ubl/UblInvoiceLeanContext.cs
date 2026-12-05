using Novolis.Xsd.Ubl.Lean;

namespace Novolis.Documents.Unit.Ubl;

internal readonly record struct UblInvoiceLeanContext(
    string Currency,
    string InvoiceId,
    string SupplierName,
    string CustomerName,
    bool IsCreditNote,
    string Logo);

internal static class UblInvoiceLeanContextFactory
{
    internal static UblInvoiceLeanContext Create(InvoiceBase invoice, string? logoPath)
    {
        var currency = invoice.DocumentCurrencyCode?.Value
            ?? invoice.LegalMonetaryTotal.PayableAmount.currencyID
            ?? "EUR";
        var isCreditNote = string.Equals(
            invoice.InvoiceTypeCode?.Value,
            "381",
            StringComparison.OrdinalIgnoreCase);
        return new UblInvoiceLeanContext(
            currency,
            invoice.ID.Value,
            UblInvoiceFormatting.PartyName(invoice.AccountingSupplierParty.Party) ?? "Supplier",
            UblInvoiceFormatting.PartyName(invoice.AccountingCustomerParty.Party) ?? "Customer",
            isCreditNote,
            UblInvoicePaths.ResolveLogoPath(logoPath));
    }
}

internal static class UblInvoicePaths
{
    internal static string ResolveLogoPath(string? logoPath)
    {
        if (!string.IsNullOrWhiteSpace(logoPath) && File.Exists(logoPath))
            return logoPath;
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "TestData", "logo-icon.svg");
            if (File.Exists(candidate))
                return candidate;
            dir = dir.Parent;
        }

        return string.Empty;
    }
}