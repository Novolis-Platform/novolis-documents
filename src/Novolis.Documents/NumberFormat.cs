using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Formatting metadata for a semantic number.</summary>
public sealed record NumberFormat
{
    /// <summary>Number presentation style.</summary>
    public NumberStyle Style { get; init; } = NumberStyle.Decimal;

    /// <summary>ISO currency code for currency values.</summary>
    public string? CurrencyCode { get; init; }

    /// <summary>Optional fixed decimal precision.</summary>
    public int? DecimalPlaces { get; init; }

    /// <summary>Creates a decimal format.</summary>
    public static NumberFormat Decimal(int? decimalPlaces = null) =>
        new() { Style = NumberStyle.Decimal, DecimalPlaces = decimalPlaces };

    /// <summary>Creates an integer format.</summary>
    public static NumberFormat Integer() => new() { Style = NumberStyle.Integer, DecimalPlaces = 0 };

    /// <summary>Creates a quantity format.</summary>
    public static NumberFormat Quantity(int? decimalPlaces = null) =>
        new() { Style = NumberStyle.Quantity, DecimalPlaces = decimalPlaces };

    /// <summary>Creates a percentage format.</summary>
    public static NumberFormat Percentage(int? decimalPlaces = null) =>
        new() { Style = NumberStyle.Percentage, DecimalPlaces = decimalPlaces };

    /// <summary>Creates a currency format.</summary>
    public static NumberFormat Currency(string currencyCode, int? decimalPlaces = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyCode);
        return new()
        {
            Style = NumberStyle.Currency,
            CurrencyCode = currencyCode.Trim().ToUpperInvariant(),
            DecimalPlaces = decimalPlaces,
        };
    }
}
