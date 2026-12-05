using System.Globalization;
using System.Text;
using Novolis.Xsd.Ubl.Lean;

namespace Novolis.Documents.Unit.Ubl;

internal static class UblInvoiceFormatting
{
    static readonly CultureInfo Nb = CultureInfo.GetCultureInfo("nb-NO");

    internal static string FormatDate(DateTime date) => date.ToString("dd.MM.yyyy", Nb);

    internal static string Amount(decimal amount) => amount.ToString("N2", Nb);

    internal static string Money(decimal amount, string currency) => $"{Amount(amount)} {currency}";

    internal static string? PartyName(PartyBase? party) =>
        party?.PartyName?.FirstOrDefault()?.Name?.Value
        ?? party?.PartyLegalEntity?.FirstOrDefault()?.RegistrationName?.Value;

    internal static void Append(StringBuilder builder, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            builder.AppendLine(value.Trim());
    }

    internal static void Append(List<string> lines, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            lines.Add(value.Trim());
    }

    internal static string? JoinNonEmpty(string separator, params string?[] parts)
    {
        var values = parts
            .Where(static part => !string.IsNullOrWhiteSpace(part))
            .Select(static part => part!.Trim())
            .ToArray();
        return values.Length == 0 ? null : string.Join(separator, values);
    }
}