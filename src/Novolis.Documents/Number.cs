using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Numeric content with formatting retained separately from its value.</summary>
public sealed record Number(decimal Value, NumberFormat Format) : IContent
{
    /// <summary>Creates a decimal number.</summary>
    public Number(decimal value)
        : this(value, NumberFormat.Decimal())
    {
    }
}
