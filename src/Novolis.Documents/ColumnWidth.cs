using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Column width resolution policy.</summary>
public abstract record ColumnWidth
{
    /// <summary>Fixed width in points.</summary>
    public sealed record Fixed(float Points) : ColumnWidth;

    /// <summary>Width measured from the column's content.</summary>
    public sealed record Auto : ColumnWidth;

    /// <summary>Share of remaining width.</summary>
    public sealed record Weight(float Value) : ColumnWidth;

    /// <summary>Creates a fixed-width policy.</summary>
    public static ColumnWidth FixedPoints(float points) => new Fixed(points);

    /// <summary>Creates an automatic-width policy.</summary>
    public static ColumnWidth AutoSize() => new Auto();

    /// <summary>Creates a weighted-width policy.</summary>
    public static ColumnWidth WeightBy(float value = 1f) => new Weight(value);
}
