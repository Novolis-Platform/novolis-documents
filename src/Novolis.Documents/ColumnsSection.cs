using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Horizontal composition contained in one document-flow section.</summary>
public sealed class ColumnsSection : ISection, IContent
{
    /// <summary>Creates a columns section.</summary>
    public ColumnsSection(
        IEnumerable<Column> columns,
        float gapPt = 12f,
        SectionLayout? layout = null)
    {
        ArgumentNullException.ThrowIfNull(columns);
        Columns = columns.ToArray();
        GapPt = gapPt;
        Layout = layout ?? new SectionLayout { KeepTogether = true };
    }

    /// <summary>Columns in left-to-right order.</summary>
    public IReadOnlyList<Column> Columns { get; }

    /// <summary>Gap between columns in points.</summary>
    public float GapPt { get; }

    /// <summary>Pagination policy.</summary>
    public SectionLayout Layout { get; }

    /// <summary>Optional source provenance.</summary>
    public ContentOrigin? Origin { get; init; }
}
