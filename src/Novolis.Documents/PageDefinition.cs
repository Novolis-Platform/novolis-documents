using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Sections assigned to a unique first or last page role.</summary>
public sealed class PageDefinition
{
    /// <summary>Creates a page definition.</summary>
    public PageDefinition(IEnumerable<ISection> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        Sections = sections.ToArray();
    }

    /// <summary>Creates an empty page definition.</summary>
    public PageDefinition()
        : this(Array.Empty<ISection>())
    {
    }

    /// <summary>Sections in page order.</summary>
    public IReadOnlyList<ISection> Sections { get; }
}
