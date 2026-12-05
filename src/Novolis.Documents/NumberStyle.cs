using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Number presentation styles retained until rendering.</summary>
public enum NumberStyle
{
    /// <summary>Locale-aware decimal value.</summary>
    Decimal,

    /// <summary>Whole-number presentation.</summary>
    Integer,

    /// <summary>Quantity presentation.</summary>
    Quantity,

    /// <summary>Percentage presentation.</summary>
    Percentage,

    /// <summary>Currency presentation.</summary>
    Currency,
}
