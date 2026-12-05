using Novolis.Documents;

namespace Novolis.Documents.Layout;

/// <summary>Fragment of a columns section.</summary>
public sealed record ColumnsFragment : SectionFragment
{
    /// <summary>Creates a columns fragment with resolved widths.</summary>
    public ColumnsFragment(
        ISection source,
        float heightPt,
        IReadOnlyList<float>? columnWidths = null)
        : base(source, heightPt)
    {
        ColumnWidths = columnWidths ?? [];
    }

    /// <summary>Resolved column widths in points.</summary>
    public IReadOnlyList<float> ColumnWidths { get; }
}
