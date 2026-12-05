using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>A normal vertically flowing section.</summary>
public sealed class Section : ISection, IContainer
{
    /// <summary>Creates a section from semantic content.</summary>
    public Section(IEnumerable<IContent> contents, SectionLayout? layout = null)
    {
        ArgumentNullException.ThrowIfNull(contents);
        Contents = Copy(contents);
        Layout = layout ?? SectionLayout.Default;
    }

    /// <summary>Creates an empty section.</summary>
    public Section(SectionLayout? layout = null)
        : this(Array.Empty<IContent>(), layout)
    {
    }

    /// <inheritdoc />
    public IReadOnlyList<IContent> Contents { get; }

    /// <summary>Pagination policy.</summary>
    public SectionLayout Layout { get; }

    /// <summary>Optional source provenance.</summary>
    public ContentOrigin? Origin { get; init; }

    static IReadOnlyList<T> Copy<T>(IEnumerable<T> values) =>
        new ReadOnlyCollection<T>(values.ToArray());
}
